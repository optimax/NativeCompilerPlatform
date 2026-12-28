program Sets;
{ Sets of an enumeration, a subrange, Byte and characters (1, 8, 32 and 32 bytes, a set of 'a'..'z' laid out over #0..#255
  as Delphi's dcc64 37.0 lays it out): +, -, *, =, <>, <=, >=, in (of constant sets, constructors with variables and
  ranges, and set variables), Include, Exclude, an element outside the set's range, SizeOf. dcc64 prints the same. }
type
  TColor = (Red, Green, Blue, Yellow);
  TColors = set of TColor;
  TDigits = set of 0..9;
  TBytes = set of Byte;
  TLetters = set of 'a'..'z';
  TMiddle = set of 40..90;
  TEights = set of 8..15;

var
  A, B, C: TColors;
  D: TDigits;
  Bs, Cs: TBytes;
  L: TLetters;
  M: TMiddle;
  E8: TEights;
  Col: TColor;
  I, K: Integer;
  Ch: Char;

procedure Show(S: TColors);
var
  X: TColor;
begin
  Write('[');
  for X := Low(TColor) to High(TColor) do
    if X in S then
      Write(Ord(X));
  WriteLn(']');
end;

procedure ShowBytes(const S: TBytes);
var
  X: Integer;
begin
  Write('{');
  for X := 0 to 255 do
    if X in S then
      Write(' ', X);
  WriteLn(' }');
end;

begin
  A := [Red, Blue];
  B := [Green, Blue];
  Show(A + B);
  Show(A - B);
  Show(A * B);
  Show([]);
  WriteLn(A = B, ' ', A <> B, ' ', [Blue] <= A, ' ', A >= [Red], ' ', A <= B, ' ', A = [Blue, Red]);
  Col := Yellow;
  C := [Red, Col];
  Show(C);
  Include(C, Green);
  Exclude(C, Red);
  Show(C);
  WriteLn(Green in C, ' ', Red in C, ' ', Col in [Green..Yellow], ' ', Col in [Red, Green]);
  D := [1, 3, 5, 7, 9];
  K := 0;
  for I := 0 to 9 do
    if I in D then
      Inc(K, I);
  WriteLn(K, ' ', 10 in D, ' ', -1 in D);
  Bs := [0, 100, 200..202, 255];
  I := 150;
  Bs := Bs + [I, I + 1];
  ShowBytes(Bs);
  Cs := [100, 150];
  ShowBytes(Bs * Cs);
  ShowBytes(Bs - Cs);
  WriteLn(Cs <= Bs, ' ', Bs <= Cs, ' ', Bs = Bs + [], ' ', Bs <> Cs);
  Exclude(Bs, 0);
  Include(Bs, 1);
  ShowBytes(Bs);
  L := ['a'..'e', 'x'];
  K := 0;
  for Ch := 'a' to 'z' do
    if Ch in L then
      Inc(K);
  WriteLn(K, ' ', 'c' in L, ' ', 'y' in L, ' ', SizeOf(L), ' ', SizeOf(TMiddle), ' ', SizeOf(TBytes), ' ', SizeOf(TColors));
  Ch := 'q';
  WriteLn(Ch in ['a'..'z', 'A'..'Z', '_'], ' ', Ch in ['0'..'9'], ' ', '5' in ['0'..'9']);
  M := [40, 50..52, 90];
  I := 51;
  WriteLn(I in M, ' ', 53 in M, ' ', 90 in M, ' ', 39 in M);
  D := [I - 50, 2..4];
  WriteLn(1 in D, ' ', 3 in D, ' ', 5 in D);
  WriteLn([50..52] <= M, ' ', M = [40, 50..52, 90], ' ', M <= [40..60]);
  D := [8, 9];
  E8 := D;
  WriteLn(8 in E8, ' ', 9 in E8, ' ', 10 in E8);
  E8 := [9, 12];
  D := E8;
  WriteLn(9 in D, ' ', 8 in D);
end.

(* Output:
[012]
[0]
[2]
[]
FALSE TRUE TRUE TRUE FALSE TRUE
[03]
[13]
TRUE FALSE TRUE FALSE
25 FALSE FALSE
{ 0 100 150 151 200 201 202 255 }
{ 100 150 }
{ 0 151 200 201 202 255 }
TRUE FALSE TRUE TRUE
{ 1 100 150 151 200 201 202 255 }
6 TRUE FALSE 32 8 32 1
TRUE FALSE TRUE
TRUE FALSE TRUE FALSE
TRUE TRUE FALSE
TRUE TRUE FALSE
TRUE TRUE FALSE
TRUE FALSE
*)
