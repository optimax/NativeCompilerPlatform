program Randoms;

{ System's Random, Randomize and RandSeed, as dcc64 37.0's programs give them (TO-DO-PAS "Native Pascal: System's
  Random"): RandSeed is 0 at the start, and each number steps it to RandSeed * 134775813 + 1, wrapped to 32 bits;
  Random(N) is the step's 32 bits times N's, both read as unsigned, shifted right by 32 (0 for N = 0, and for N below 0
  the step times 2^32 + N); Random without a range is the step divided by 2^32, from 0 up to below 1. An Int64, a
  Cardinal or a Byte given as the range is converted to an Integer, and Random(N) is an Integer. DefaultRandom32 steps
  RandSeed and returns it as a Cardinal, DefaultRandomize makes RandSeed the seed's low 32 bits xor its high 32 bits, and
  Randomize changes RandSeed (from the clock, so only that is checked). Random is an ordinary function too: each
  overload as a procedural value, its calls evaluated left to right, its result given to an open array as one element.
  The output at the end is dcc64 37.0's. }

{$APPTYPE CONSOLE}

const
  Ranges: array[0..11] of Integer = (100, 0, 1, -1, -100, MaxInt, -MaxInt - 1, 2, 7, 1000000, -7, 65536);
  Seeds: array[0..8] of Integer = (0, 1, -1, 12345, MaxInt, -MaxInt - 1, 649090867, 1298181734, -1498392781);
  Randomizations: array[0..5] of UInt64 = (0, 1, $FFFFFFFF, $100000005, $FFFFFFFFFFFFFFFF, $123456789ABCDEF0);

{ The first numbers from RandSeed's value at the start. }
procedure FromTheStart;
var
  I: Integer;
begin
  WriteLn('RandSeed at the start: ', RandSeed);
  for I := 1 to 5 do
    Write(Random(100), ' ');
  WriteLn('-> ', RandSeed);
end;

{ Each range from each seed: the numbers, then RandSeed after them. }
procedure Ranged;
var
  I, J: Integer;
begin
  for I := Low(Seeds) to High(Seeds) do
  begin
    RandSeed := Seeds[I];
    Write('seed ', Seeds[I], ':');
    for J := Low(Ranges) to High(Ranges) do
      Write(' ', Random(Ranges[J]));
    WriteLn(' -> ', RandSeed);
  end;
end;

{ Random without a range from each seed: the number, its 32 bits, and RandSeed after it. }
procedure Reals;
var
  I: Integer;
  X: Extended;
begin
  for I := Low(Seeds) to High(Seeds) do
  begin
    RandSeed := Seeds[I];
    X := Random;
    WriteLn('real from ', Seeds[I], ': ', X:0:15, ' ', X * 4294967296.0:0:0, ' -> ', RandSeed);
  end;
  RandSeed := 0;
  for I := 1 to 4 do
    Write(Random:0:12, ' ');
  WriteLn('-> ', RandSeed);
end;

{ Ranges of other integer types, converted to an Integer. }
procedure Converted;
var
  L: Int64;
  C: Cardinal;
  B: Byte;
begin
  L := $100000005;
  RandSeed := 12345;
  WriteLn('Int64 $100000005: ', Random(L), ', SizeOf ', SizeOf(Random(L)), ' and ', SizeOf(Random), ' -> ', RandSeed);
  L := 10000000000;
  RandSeed := 12345;
  WriteLn('Int64 10000000000: ', Random(L));
  C := $FFFFFFFF;
  RandSeed := 12345;
  WriteLn('Cardinal $FFFFFFFF: ', Random(C));
  B := 200;
  RandSeed := 12345;
  WriteLn('Byte 200: ', Random(B));
end;

{ A die thrown 10,000 times and numbers below 1000 summed, from one seed. }
procedure Many;
var
  I, Sum: Integer;
  Counts: array[1..6] of Integer;
begin
  for I := 1 to 6 do
    Counts[I] := 0;
  Sum := 0;
  RandSeed := 2026;
  for I := 1 to 10000 do
  begin
    Inc(Counts[Random(6) + 1]);
    Inc(Sum, Random(1000));
  end;
  for I := 1 to 6 do
    Write(Counts[I], ' ');
  WriteLn('sum ', Sum, ' -> ', RandSeed);
end;

{ DefaultRandomize, DefaultRandom32 and Randomize. }
procedure Seeding;
var
  I: Integer;
begin
  RandSeed := 5;
  for I := Low(Randomizations) to High(Randomizations) do
  begin
    DefaultRandomize(Randomizations[I]);
    WriteLn('DefaultRandomize(', Randomizations[I], '): ', RandSeed);
  end;
  RandSeed := 0;
  for I := 1 to 3 do
    Write(DefaultRandom32, ' ');
  WriteLn('-> ', RandSeed);
  RandSeed := 42;
  Randomize;
  WriteLn('Randomize changes RandSeed: ', RandSeed <> 42);
end;

procedure Show(const Values: array of Integer);
begin
  WriteLn('open array of ', Length(Values), ': ', Values[0]);
end;

{ Random as a procedural value, in an array constructor, in an expression and given to an open array. }
procedure AsAFunction;
var
  F: function: Extended;
  G: function(const ARange: Integer): Integer;
  Values: TArray<Integer>;
begin
  F := Random;
  G := Random;
  RandSeed := 99;
  WriteLn(F():0:15, ' ', G(1000), ' -> ', RandSeed);
  RandSeed := 99;
  WriteLn(Random():0:15, ' ', Random(1000), ' -> ', RandSeed);
  RandSeed := 7;
  Values := [Random(10), Random(10), Random(10)];
  WriteLn(Values[0], ' ', Values[1], ' ', Values[2], ' -> ', RandSeed);
  RandSeed := 7;
  WriteLn(Random(10) - Random(10) * 2, ' -> ', RandSeed);
  RandSeed := 7;
  Show(Random(10));
end;

begin
  FromTheStart;
  Ranged;
  Reals;
  Converted;
  Many;
  Seeding;
  AsAFunction;
end.

(* Output:
RandSeed at the start: 0
0 3 86 20 27 -> 1172187917
seed 0: 0 0 0 870078619 1172187889 1442366880 684384293 0 2 425673 352239542 31116 -> 2039224980
seed 1: 3 0 0 1172187916 -1410233602 684384293 347453116 0 2 82012 2039224976 4624 -> 303092965
seed -1: 96 0 0 567969322 -540358016 52865820 1021315471 1 2 769335 -1334745899 57607 -> -519610301
seed 12345: 38 0 0 -1917230140 -1573353830 733578529 944824232 0 0 923123 -108959003 21000 -> 1376306845
seed 2147483647: 46 0 0 -1579514326 1607125682 1126607643 2095057295 0 5 269335 812737752 24839 -> 1627873347
seed -2147483648: 50 0 0 -1277405029 -975295809 368625056 1758126117 1 6 925673 -1795244110 63884 -> -108258668
seed 649090867: 0 0 0 -596792290 870078599 586093958 1442366881 0 1 372238 1828254907 5374 -> 352239543
seed 1298181734: 99 0 0 -2063663199 567969309 1877304683 52865820 0 6 318802 -990697025 45169 -> -1334745894
seed -1498392781: 50 0 0 1550691358 -1277405099 1659835781 368625057 1 4 872238 -319228745 38142 -> -1795244105
real from 0: 0.000000000232831 1 -> 1
real from 1: 0.031379939522594 134775814 -> 134775814
real from -1: 0.968620060943067 4160191484 -> -134775812
real from 12345: 0.385350532364100 1655067934 -> 1655067934
real from 2147483647: 0.468620060943067 2012707836 -> 2012707836
real from -2147483648: 0.500000000232831 2147483649 -> -2147483647
real from 649090867: 0.000000000000000 0 -> 0
real from 1298181734: 0.999999999767169 4294967295 -> -1
real from -1498392781: 0.500000000000000 2147483648 -> -2147483648
0.000000000233 0.031379939523 0.861048467224 0.202580965124 -> 870078620
Int64 $100000005: 1, SizeOf 4 and 8 -> 1655067934
Int64 10000000000: 543369455
Cardinal $FFFFFFFF: 1655067933
Byte 200: 77
1636 1639 1740 1641 1677 1667 sum 4958927 -> -372002614
DefaultRandomize(0): 0
DefaultRandomize(1): 1
DefaultRandomize(4294967295): -1
DefaultRandomize(4294967301): 4
DefaultRandomize(18446744073709551615): 0
DefaultRandomize(1311768467463790320): -2004318072
1 134775814 3698175007 -> -596792289
Randomize changes RandSeed: TRUE
0.106613989919424 168 -> 723977649
0.106613989919424 168 -> 723977649
2 8 2 -> 1081369482
-14 -> -691233611
open array of 1: 2
*)
