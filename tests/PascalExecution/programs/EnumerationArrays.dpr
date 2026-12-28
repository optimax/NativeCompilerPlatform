program EnumerationArrays;

{$APPTYPE CONSOLE}

{ Dynamic arrays of enumerations and of ByteBool, WordBool and LongBool, which Native Pascal's code holds as HNIR's arrays of
  their EnumTypes, as C#'s arrays of an enum (TO-DO-PAS "Native Pascal: Neutral Declarations Keep a Crossing Type's Identity";
  Documents/architecture/pascal-csharp-across-draft.md, section 6.14), their output unchanged: SetLength, Copy, +, Concat,
  Insert and Delete; for-in; open arrays given a dynamic array, a static array (written through a var one, its own bytes), a
  bracketed list, a single value, and copied on entry; a var array grown and a function's result; TArray<TKind> and
  TList<TKind>; TBytes(Kinds) and back, the same array; arrays of arrays; a record's field and an array of records; arrays of
  a subrange, of an enumeration of values past 127, of negative ones and of one sized $Z4; Ord of their elements; a unit's
  enumeration's arrays, from its source and from its .nlib. The output is dcc64's. }

uses
  System.SysUtils, System.Generics.Collections, EnumerationArraysUnit;

type
  TKind = (kRed, kGreen, kBlue);
  TKinds = array of TKind;
  TNested = array of TKinds;
  TSub = kGreen..kBlue;
  TBig = (bOne = 1, bMany = 200);
  TSigned = (sLow = -5, sHigh = 5);
{$Z4}
  TWide = (zA, zB, zC);
{$Z1}
  TBag = record
    Kinds: TKinds;
    Count: Integer;
  end;

function Text(const A: array of TKind): string;
var
  K: TKind;
begin
  Result := IntToStr(Length(A)) + ':';
  for K in A do
    Result := Result + ' ' + IntToStr(Ord(K));
end;

procedure Paint(var A: array of TKind);
begin
  if Length(A) > 0 then
    A[0] := kBlue;
end;

procedure Owned(A: array of TKind);
begin
  if Length(A) > 0 then
    A[High(A)] := kRed;
  WriteLn('owned ', Text(A));
end;

procedure Grow(var A: TKinds);
begin
  SetLength(A, Length(A) + 1);
  A[High(A)] := kGreen;
end;

function Made: TKinds;
begin
  Result := [kGreen, kBlue];
end;

function Truths(const A: array of ByteBool): string;
var
  B: ByteBool;
begin
  Result := '';
  for B in A do
    Result := Result + IntToStr(Ord(B)) + ' ';
end;

var
  K, L, M: TKinds;
  N: TNested;
  Bag: TBag;
  Bags: array of TBag;
  Fixed: array[0..2] of TKind;
  T: TArray<TKind>;
  List: TList<TKind>;
  Bytes: TBytes;
  Subs: array of TSub;
  Bigs: array of TBig;
  Signed: array of TSigned;
  Wides: array of TWide;
  BB, BC: array of ByteBool;
  WB: array of WordBool;
  LB: array of LongBool;
  Tones: TShades;
  Palette: TPalette;
  E: TKind;
  I: Integer;
begin
  SetLength(K, 3);
  WriteLn('new ', Text(K));
  K[1] := kBlue;
  K[2] := kGreen;
  L := K;
  SetLength(K, 2);
  WriteLn('shrunk ', Text(K), ' / ', Text(L));

  M := Copy(L, 1, 2);
  WriteLn('copy ', Text(M), ' / ', Text(Copy(L)));
  M := M + [kRed] + K;
  WriteLn('plus ', Text(M));
  M := Concat(K, [kGreen], L);
  WriteLn('concat ', Text(M));
  Insert(kRed, M, 1);
  Insert([kBlue, kBlue], M, 0);
  WriteLn('insert ', Text(M));
  Delete(M, 2, 3);
  WriteLn('delete ', Text(M));

  Write('for-in');
  for E in M do
    Write(' ', Ord(E));
  WriteLn(' ', Length(M), ' ', High(M), ' ', Low(M), ' ', M[0] > M[High(M)]);

  E := kBlue;
  Fixed[0] := kRed;
  Fixed[1] := kGreen;
  Fixed[2] := kRed;
  Paint(Fixed);
  Paint(M);
  WriteLn('open ', Text(Fixed), ' / ', Text(M), ' / ', Text([kGreen, kRed, kBlue]), ' / ', Text([]), ' / ', Text(E));
  Owned(L);
  Owned(Fixed);
  WriteLn('kept ', Text(L), ' / ', Text(Fixed));

  Grow(L);
  WriteLn('grown ', Text(L), ' / ', Text(Made));

  T := [kBlue, kRed, kGreen];
  WriteLn('tarray ', Text(T));
  List := TList<TKind>.Create;
  List.AddRange(T);
  List.Add(kRed);
  List.Sort;
  WriteLn('list ', Text(List.ToArray), ' ', List.IndexOf(kGreen), ' ', List.Contains(kBlue), ' ', Ord(List[3]));
  List.Reverse;
  for E in List do
    Write(Ord(E), ' ');
  WriteLn;
  List.Free;

  Bytes := TBytes(L);
  Bytes[0] := 2;
  WriteLn('bytes ', Length(Bytes), ' ', Bytes[1], ' ', Ord(L[0]));
  K := TKinds(Bytes);
  WriteLn('kinds ', Text(K), ' ', Pointer(K) = Pointer(L));

  N := [K, Made];
  SetLength(N, 3, 2);
  N[2][1] := kBlue;
  WriteLn('nested ', Length(N), ' ', Text(N[0]), ' / ', Text(N[1]), ' / ', Text(N[2]), ' / ', Text(K));

  Bag.Kinds := Made;
  Bag.Count := 2;
  Grow(Bag.Kinds);
  SetLength(Bags, 2);
  Bags[1] := Bag;
  Bags[1].Kinds[0] := kRed;
  WriteLn('record ', Text(Bag.Kinds), ' / ', Text(Bags[1].Kinds), ' / ', Length(Bags[0].Kinds), ' ', Bags[1].Count);

  Subs := [kGreen, kBlue];
  SetLength(Subs, 3);
  Bigs := [bMany, bOne];
  Signed := [sLow, sHigh];
  Wides := [zC, zA];
  Insert(zB, Wides, 1);
  WriteLn('others ', Ord(Subs[1]), ' ', Ord(Subs[2]), ' ', Ord(Bigs[0]), ' ', Ord(Signed[0]), ' ', Ord(Signed[1]), ' ',
    Ord(Wides[0]), Ord(Wides[1]), Ord(Wides[2]), ' ', SizeOf(Wides[0]));

  I := 1;
  BB := [True, False, ByteBool(I)];
  BC := Copy(BB, 1, 2) + [True];
  Insert(False, BC, 0);
  Delete(BC, 1, 1);
  WB := [True];
  SetLength(WB, 2);
  SetLength(LB, 2);
  LB[1] := WB[0];
  WriteLn('booleans ', Truths(BB), '/ ', Truths(BC), '/ ', Ord(WB[0]), ' ', Ord(WB[1]), ' ', Ord(LB[0]), ' ', Ord(LB[1]), ' ',
    BB[2] = BB[0], ' ', BB[2], ' ', Length(BC));
  for I := 0 to High(LB) do
    Write(LB[I], ' ');
  WriteLn;

  Tones := Shades(4);
  Palette.Shades := Tones;
  Darken(Palette.Shades);
  Kept := Tones;
  WriteLn('unit ', ShadeText(Tones), '/ ', ShadeText(Palette.Shades), '/ ', ShadeText(Kept), Length(Kept));
end.

(* Output:
new 3: 0 0 0
shrunk 2: 0 2 / 3: 0 2 1
copy 2: 2 1 / 3: 0 2 1
plus 5: 2 1 0 0 2
concat 6: 0 2 1 0 2 1
insert 9: 2 2 0 0 2 1 0 2 1
delete 6: 2 2 1 0 2 1
for-in 2 2 1 0 2 1 6 5 0 TRUE
open 3: 2 1 0 / 6: 2 2 1 0 2 1 / 3: 1 0 2 / 0: / 1: 2
owned 3: 0 2 0
owned 3: 2 1 0
kept 3: 0 2 1 / 3: 2 1 0
grown 4: 0 2 1 1 / 2: 1 2
tarray 3: 2 0 1
list 4: 0 0 1 2 2 TRUE 2
2 1 0 0 
bytes 4 2 2
kinds 4: 2 2 1 1 TRUE
nested 3 2: 2 2 / 2: 1 2 / 2: 0 2 / 4: 2 2 1 1
record 3: 0 2 1 / 3: 0 2 1 / 0 2
others 2 0 200 -5 5 210 4
booleans -1 0 1 / 0 1 -1 / -1 0 0 -1 TRUE TRUE 3
FALSE TRUE 
unit light medium dark light / dark dark dark dark dark / light medium dark light 4
*)

(* Libraries: EnumerationArraysUnit *)
