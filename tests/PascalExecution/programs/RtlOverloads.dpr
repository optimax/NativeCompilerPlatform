program RtlOverloads;

{$APPTYPE CONSOLE}

{ The run-time library's overloads the VCL calls, with those Delphi declares beside them, as dcc64 37.0 runs them (TO-DO-PAS
  "Native Pascal: The Run-Time Library's Overloads the VCL Calls"). TStringBuilder's ToString, ToString(False) and
  ToString(True), which cuts the capacity to the length where they differ (an empty builder's to 0), the capacity grown
  from it, and ToString of a part, '' for no characters wherever it starts (Vcl.Graphics' calls); string.Compare's twelve
  overloads: two strings or their parts from an index, Length characters of each, with IgnoreCase, TCompareOptions or a
  locale (Swedish orders a ring after z), the six arguments' one as System.Actions calls it, Length 0, a negative Length
  (the rest of each string), a Length past a string's end where Delphi reads its #0, empty strings below any other, and
  each option of Windows' (non-spacing marks, diacritics, symbols, widths, kana, digits as numbers, the string sort,
  linguistic casing); TInterlocked.CompareExchange of a class T as Vcl.Controls calls it (a list made once), of another
  class with Succeeded, and its overloads of TObject, Pointer, Integer, Cardinal, Int64, UInt64, Double and Single (by
  their bits: -0.0 is not 0.0) and Boolean, each with and without Succeeded. The output is dcc64's. }

uses
  System.SysUtils, System.Classes, System.SyncObjs;

const
  Invariant = $007F;
  Swedish = 1053;
  English = 1033;

type
  TNode = class
    Name: string;
    constructor Create(const AName: string);
  end;

constructor TNode.Create(const AName: string);
begin
  Name := AName;
end;

function NameOf(Node: TObject): string;
begin
  if Node = nil then
    Result := 'nil'
  else
    Result := (Node as TNode).Name;
end;

procedure Builders;
var
  B: TStringBuilder;
  S, T: string;
begin
  B := TStringBuilder.Create;
  B.Append('Hello');
  WriteLn(B.Length, ' ', B.Capacity);
  S := B.ToString;
  WriteLn(S, ' ', B.Capacity);
  S := B.ToString(False);
  WriteLn(S, ' ', B.Capacity);
  S := B.ToString(True);
  WriteLn(S, ' ', B.Capacity);
  B.Append(', world');
  WriteLn(B.ToString, ' ', B.Capacity);
  S := B.ToString(True);
  WriteLn(S, ' ', B.Capacity);
  T := B.ToString(True);
  B[0] := 'J';
  WriteLn(T, ' ', B.ToString, ' ', B.Capacity);
  B.Append('!');
  WriteLn(B.Capacity);
  WriteLn(B.ToString(True), ' ', B.Capacity);
  B.Clear;
  WriteLn('[', B.ToString(True), '] ', B.Capacity, ' ', B.Length);
  B.Append('abc');
  WriteLn(B.ToString, ' ', B.Capacity);
  B.Append('defghijklmnopqrstuvwxyz');
  WriteLn(B.ToString, ' ', B.Capacity);
  WriteLn(B.ToString(1, 2));
  WriteLn('[', B.ToString(5, 0), '] [', B.ToString(-5, 0), '] [', B.ToString(100, 0), ']');
  B.Free;
  B := TStringBuilder.Create(4, 10);
  B.Append('abcdef');
  WriteLn(B.ToString(False), ' ', B.Capacity, ' ', B.MaxCapacity);
  WriteLn(B.ToString(True), ' ', B.Capacity, ' ', B.MaxCapacity);
  B.Free;
end;

procedure Comparisons;
var
  A, B, AE, EAcute, FullA, Ring: string;
begin
  A := 'Apple.Pie';
  B := 'apple.pie';
  WriteLn('two: ', string.Compare(A, B), ' ', string.Compare(B, A), ' ', string.Compare(A, A));
  WriteLn('two locale: ', string.Compare(A, B, English), ' ', string.Compare(A, B, Invariant));
  WriteLn('ignorecase: ', string.Compare(A, B, True), ' ', string.Compare(A, B, False));
  WriteLn('ignorecase locale: ', string.Compare(A, B, True, English), ' ', string.Compare(A, B, False, English));
  WriteLn('options: ', string.Compare(A, B, []), ' ', string.Compare(A, B, [coIgnoreCase]), ' ', string.Compare(A, B, [coLingIgnoreCase]));
  WriteLn('options locale: ', string.Compare(A, B, [coIgnoreCase], English), ' ', string.Compare(A, B, [], Invariant));
  WriteLn('five: ', string.Compare(A, 0, B, 0, 5), ' ', string.Compare(A, 1, B, 1, 4), ' ', string.Compare(A, 6, B, 6, 3));
  WriteLn('five locale: ', string.Compare(A, 0, B, 0, 5, English), ' ', string.Compare(A, 1, B, 1, 4, Invariant));
  WriteLn('six: ', string.Compare(A, 0, B, 0, 5, True), ' ', string.Compare(A, 0, B, 0, 5, False), ' ', string.Compare(A, 0, B, 0, 9, True));
  WriteLn('seven: ', string.Compare(A, 0, B, 0, 5, True, English), ' ', string.Compare(A, 0, B, 0, 5, False, Invariant));
  WriteLn('six options: ', string.Compare(A, 0, B, 0, 5, [coIgnoreCase]), ' ', string.Compare(A, 0, B, 0, 5, []));
  WriteLn('seven options: ', string.Compare(A, 0, B, 0, 5, [coIgnoreCase], English), ' ', string.Compare(A, 0, B, 0, 5, [], Invariant));
  WriteLn('category: ', string.Compare('File', 0, 'file.Recent', 0, 4, True), ' ', string.Compare('Edit', 0, 'file.Recent', 0, 4, True));
  WriteLn('length 0: ', string.Compare('abc', 0, 'xyz', 0, 0), ' ', string.Compare('abc', 1, 'xyz', 2, 0, True));
  WriteLn('length -1: ', string.Compare('xabc', 1, 'yabd', 1, -1), ' ', string.Compare('xabc', 1, 'yabc', 1, -1), ' ', string.Compare('xab', 1, 'yabc', 1, -1));
  WriteLn('length past: ', string.Compare('abc', 0, 'abcd', 0, 4), ' ', string.Compare('abcd', 0, 'abc', 0, 4), ' ', string.Compare('abc', 0, 'abc', 0, 4));
  WriteLn('empty: ', string.Compare('', ''), ' ', string.Compare('', 'a'), ' ', string.Compare('a', ''));
  WriteLn('empty six: ', string.Compare('', 0, 'abc', 1, 0, True), ' ', string.Compare('abc', 2, '', 0, 0, False), ' ', string.Compare('', 0, '', 0, 3, True));
  WriteLn('empty options: ', string.Compare('', 'A', [coIgnoreCase]), ' ', string.Compare('', 3, 'abc', 1, 0, []));
  EAcute := 'caf' + #$E9;
  WriteLn('nonspace: ', string.Compare(EAcute, 'cafe'), ' ', string.Compare(EAcute, 'cafe', [coIgnoreNonSpace]), ' ', string.Compare(EAcute, 'CAFE', [coIgnoreNonSpace, coIgnoreCase]));
  WriteLn('diacritic: ', string.Compare(EAcute, 'cafe', [coLingIgnoreDiacritic]), ' ', string.Compare(EAcute, 0, 'cafe', 0, 4, [coLingIgnoreDiacritic]));
  WriteLn('symbols: ', string.Compare('a-b c', 'abc'), ' ', string.Compare('a-b c', 'abc', [coIgnoreSymbols]), ' ', string.Compare('a-b c', 0, 'abcd', 0, 5, [coIgnoreSymbols]));
  FullA := #$FF21 + 'b';
  WriteLn('width: ', string.Compare(FullA, 'Ab'), ' ', string.Compare(FullA, 'Ab', [coIgnoreWidth]), ' ', string.Compare(FullA, 'ab', [coIgnoreWidth, coIgnoreCase]));
  WriteLn('kana: ', string.Compare(#$30A2, #$3042), ' ', string.Compare(#$30A2, #$3042, [coIgnoreKanatype]));
  WriteLn('digits: ', string.Compare('a10', 'a9'), ' ', string.Compare('a10', 'a9', [coDigitAsNumbers]), ' ', string.Compare('x a10', 2, 'y a9', 2, 2, [coDigitAsNumbers]));
  WriteLn('stringsort: ', string.Compare('co-op', 'coop'), ' ', string.Compare('co-op', 'coop', [coStringSort]), ' ', string.Compare('coop', 'co-op', [coStringSort]));
  WriteLn('lingcasing: ', string.Compare('ABC', 'abc', [coLingCasing]), ' ', string.Compare('ABC', 'abc', [coLingCasing, coIgnoreCase]));
  Ring := #$E5;
  WriteLn('locale: ', string.Compare(Ring, 'z', Invariant), ' ', string.Compare(Ring, 'z', Swedish), ' ', string.Compare(Ring, 'z', English));
  WriteLn('locale six: ', string.Compare('x' + Ring, 1, 'yz', 1, 1, False, Swedish), ' ', string.Compare('x' + Ring, 1, 'yz', 1, 1, [], Swedish), ' ', string.Compare('x' + Ring, 1, 'yz', 1, 1, Invariant));
  AE := 'Z' + Ring;
  WriteLn('locale ignorecase: ', string.Compare(AE, 'z' + #$C5, True, Swedish), ' ', string.Compare(AE, 'z' + #$C5, [coIgnoreCase], Swedish));
end;

procedure Exchanges;
var
  L, LList, R: TList;
  N, M, Old, First: TNode;
  O: TObject;
  P, Q: Pointer;
  I: Integer;
  C: Cardinal;
  I64: Int64;
  U64: UInt64;
  D: Double;
  S: Single;
  B, Ok: Boolean;
begin
  L := nil;
  LList := TList.Create;
  if TInterlocked.CompareExchange<TList>(L, LList, nil) <> nil then
    LList.Free;
  WriteLn('first: ', L = LList);
  LList := TList.Create;
  R := TInterlocked.CompareExchange<TList>(L, LList, nil);
  WriteLn('second: ', R <> nil, ' ', R = L, ' ', L <> LList);
  if R <> nil then
    LList.Free;
  N := TNode.Create('n');
  M := TNode.Create('m');
  First := N;
  Old := TInterlocked.CompareExchange<TNode>(N, M, N);
  WriteLn('class: ', NameOf(Old), ' ', NameOf(N));
  Old := TInterlocked.CompareExchange<TNode>(N, nil, Old, Ok);
  WriteLn('failed: ', NameOf(Old), ' ', NameOf(N), ' ', Ok);
  Old := TInterlocked.CompareExchange<TNode>(N, nil, M, Ok);
  WriteLn('succeeded: ', NameOf(Old), ' ', NameOf(N), ' ', Ok);
  Old := TInterlocked.CompareExchange<TNode>(N, M, nil, Ok);
  WriteLn('from nil: ', NameOf(Old), ' ', NameOf(N), ' ', Ok);
  O := N;
  WriteLn('object: ', NameOf(TInterlocked.CompareExchange(O, TObject(nil), TObject(M), Ok)), ' ', NameOf(O), ' ', Ok);
  WriteLn('object: ', NameOf(TInterlocked.CompareExchange(O, M, M, Ok)), ' ', NameOf(O), ' ', Ok);
  WriteLn('object: ', NameOf(TInterlocked.CompareExchange(O, M, TObject(nil))), ' ', NameOf(O));
  P := nil;
  Q := TInterlocked.CompareExchange(P, Pointer(M), nil, Ok);
  WriteLn('pointer: ', Q = nil, ' ', P = Pointer(M), ' ', Ok);
  Q := TInterlocked.CompareExchange(P, nil, nil, Ok);
  WriteLn('pointer: ', Q = Pointer(M), ' ', P = Pointer(M), ' ', Ok);
  I := 5;
  WriteLn('integer: ', TInterlocked.CompareExchange(I, 7, 5, Ok), ' ', I, ' ', Ok);
  C := $FFFFFFFF;
  WriteLn('cardinal: ', TInterlocked.CompareExchange(C, 7, 5), ' ', C);
  WriteLn('cardinal: ', TInterlocked.CompareExchange(C, 7, $FFFFFFFF), ' ', C);
  WriteLn('cardinal: ', TInterlocked.CompareExchange(C, 8, 7, Ok), ' ', C, ' ', Ok);
  WriteLn('cardinal: ', TInterlocked.CompareExchange(C, 9, 7, Ok), ' ', C, ' ', Ok);
  I64 := -1;
  WriteLn('int64: ', TInterlocked.CompareExchange(I64, $10000000000, -1, Ok), ' ', I64, ' ', Ok);
  WriteLn('int64: ', TInterlocked.CompareExchange(I64, 3, -1, Ok), ' ', I64, ' ', Ok);
  U64 := High(UInt64);
  WriteLn('uint64: ', TInterlocked.CompareExchange(U64, 2, High(UInt64)), ' ', U64);
  WriteLn('uint64: ', TInterlocked.CompareExchange(U64, 3, 1, Ok), ' ', U64, ' ', Ok);
  WriteLn('uint64: ', TInterlocked.CompareExchange(U64, High(UInt64), 2, Ok), ' ', U64, ' ', Ok);
  D := 1.5;
  WriteLn('double: ', TInterlocked.CompareExchange(D, 2.25, 1.5):0:2, ' ', D:0:2);
  WriteLn('double: ', TInterlocked.CompareExchange(D, 3.0, 1.5, Ok):0:2, ' ', D:0:2, ' ', Ok);
  D := -0.0;
  WriteLn('double zero: ', TInterlocked.CompareExchange(D, 4.0, 0.0, Ok):0:2, ' ', D:0:2, ' ', Ok);
  S := 0.5;
  WriteLn('single: ', TInterlocked.CompareExchange(S, 0.75, 0.5):0:2, ' ', S:0:2);
  WriteLn('single: ', TInterlocked.CompareExchange(S, 1.0, 0.75, Ok):0:2, ' ', S:0:2, ' ', Ok);
  WriteLn('single: ', TInterlocked.CompareExchange(S, 2.0, 0.75, Ok):0:2, ' ', S:0:2, ' ', Ok);
  B := False;
  WriteLn('boolean: ', TInterlocked.CompareExchange(B, True, False), ' ', B);
  WriteLn('boolean: ', TInterlocked.CompareExchange(B, False, False, Ok), ' ', B, ' ', Ok);
  WriteLn('boolean: ', TInterlocked.CompareExchange(B, False, True, Ok), ' ', B, ' ', Ok);
  L.Free;
  M.Free;
  First.Free;
end;

begin
  Builders;
  Comparisons;
  Exchanges;
end.

(* Output:
5 16
Hello 16
Hello 16
Hello 5
Hello, world 24
Hello, world 12
Hello, world Jello, world 12
18
Jello, world! 13
[] 0 0
abc 6
abcdefghijklmnopqrstuvwxyz 52
bc
[] [] []
abcdef 6 10
abcdef 6 10
two: 1 -1 0
two locale: 1 1
ignorecase: 0 1
ignorecase locale: 0 1
options: 1 0 0
options locale: 0 1
five: 1 0 1
five locale: 1 0
six: 0 1 0
seven: 0 1
six options: 0 1
seven options: 0 1
category: 0 -1
length 0: 0 0
length -1: -1 0 -1
length past: -1 1 0
empty: 0 -1 1
empty six: -1 1 0
empty options: -1 -1
nonspace: 1 0 0
diacritic: 0 0
symbols: -1 0 -1
width: 1 0 0
kana: -1 0
digits: -1 1 -1
stringsort: 1 -1 1
lingcasing: 1 0
locale: -1 1 -1
locale six: 1 1 -1
locale ignorecase: 0 0
first: TRUE
second: TRUE TRUE TRUE
class: n m
failed: m m FALSE
succeeded: m nil TRUE
from nil: nil m TRUE
object: m nil TRUE
object: nil nil FALSE
object: nil m
pointer: TRUE TRUE TRUE
pointer: TRUE TRUE FALSE
integer: 5 7 TRUE
cardinal: 4294967295 4294967295
cardinal: 4294967295 7
cardinal: 7 8 TRUE
cardinal: 8 8 FALSE
int64: -1 1099511627776 TRUE
int64: 1099511627776 1099511627776 FALSE
uint64: 18446744073709551615 2
uint64: 2 2 FALSE
uint64: 2 18446744073709551615 TRUE
double: 1.50 2.25
double: 2.25 2.25 FALSE
double zero: 0.00 0.00 FALSE
single: 0.50 0.75
single: 0.75 1.00 TRUE
single: 1.00 1.00 FALSE
boolean: FALSE TRUE
boolean: TRUE TRUE FALSE
boolean: TRUE FALSE TRUE
*)
