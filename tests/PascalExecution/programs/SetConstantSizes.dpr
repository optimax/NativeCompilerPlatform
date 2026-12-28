program SetConstantSizes;

{ Set constants that no declaration gives their type (TO-DO-PAS "Native Pascal: A Set Constant Without a Declared Type,
  as dcc64"), as dcc64 37.0 sizes them and goes over them: a list's type spans the bytes from its least element's to
  its greatest's, of each element of an ordinal from 0 to 255, 3 of them held in 4 and 5 to 7 in 8, [] 32 bytes; an
  operator's of two lists the one whose bytes hold the other's, else the whole set of the left one's element type
  (32 bytes of integers and characters, an enumeration's own bytes), [] beside a set that set's, whatever elements
  the result holds. A for-in loop over one that holds no element is deleted, its variable left as it was. }

{$APPTYPE CONSOLE}

type
  TColor = (Red, Green, Blue);
  TBig = (B0, B1, B2, B3, B4, B5, B6, B7, B8, B9, B10, B11, B12, B13, B14, B15, B16, B17, B18, B19, B20, B21, B22, B23,
    B24, B25, B26, B27, B28, B29, B30, B31, B32, B33, B34, B35, B36, B37, B38, B39);

const
  Pair = [1, 2];
  Empty = [];
  Byte0 = [0..7];
  Bytes01 = [0..8];
  Byte1 = [8..15];
  Top = [255];
  All = [0..255];
  Wide = [0, 200];
  Three = [0..23];
  Five = [0..39];
  Six = [0..47];
  Nine = [0..71];
  Gap = [8..15, 40];
  Letter = ['a'];
  Letters = ['a'..'z'];
  Chars = [#0..#255];
  Colors = [Red, Green];
  Truth = [True];
  Kept = [0..200] - [8..200];
  Apart = [1] * [200];
  Gone = [200] - [200];
  Disjoint = [0..15] + [40];
  Overlap = [0..15] + [8..23];
  Beside = [0..7] + [8..15];
  Within = [1..10] + [5..20];
  Around = [16..17] + [8..40];
  EmptyLeft = [] + [100];
  Empties = [] + [];
  Ends = ['a'] + ['z'];
  Twice = ([1] + [200]) + [100];
  Holding = [0..200] + [1];
  Rounded = [0..23] + [24..31];
  Past = [0..23] + [32..39];
  BigApart = [B0] + [B39];
  BigRange = [B0..B39];
  BigLast = [B39];
  BigPair = [B0, B39];
  BigPast = [B0..B23] + [B32];
  Small = [3, 1, 2];
  Some = ['c', 'a'];
  NoneLeft = [1, 2] - [1, 2];

var
  I: Integer;
  C: AnsiChar;

begin
  WriteLn(SizeOf(Pair), ' ', SizeOf(Empty), ' ', SizeOf(Byte0), ' ', SizeOf(Bytes01), ' ', SizeOf(Byte1), ' ', SizeOf(Top), ' ', SizeOf(All));
  WriteLn(SizeOf(Wide), ' ', SizeOf(Three), ' ', SizeOf(Five), ' ', SizeOf(Six), ' ', SizeOf(Nine), ' ', SizeOf(Gap));
  WriteLn(SizeOf(Letter), ' ', SizeOf(Letters), ' ', SizeOf(Chars), ' ', SizeOf(Colors), ' ', SizeOf(Truth));
  WriteLn(SizeOf(Kept), ' ', SizeOf(Apart), ' ', SizeOf(Gone), ' ', SizeOf(Disjoint), ' ', SizeOf(Overlap), ' ', SizeOf(Beside));
  WriteLn(SizeOf(Within), ' ', SizeOf(Around), ' ', SizeOf(EmptyLeft), ' ', SizeOf(Empties), ' ', SizeOf(Ends), ' ', SizeOf(Twice));
  WriteLn(SizeOf(Holding), ' ', SizeOf(Rounded), ' ', SizeOf(Past));
  WriteLn(SizeOf(BigApart), ' ', SizeOf(BigRange), ' ', SizeOf(BigLast), ' ', SizeOf(BigPair), ' ', SizeOf(BigPast));
  WriteLn(SizeOf([1, 2]), ' ', SizeOf([]), ' ', SizeOf(['a']), ' ', SizeOf([0..255]), ' ', SizeOf((Pair)));
  I := 7;
  for I in Empty do
    WriteLn(I);
  WriteLn(I);
  for I in NoneLeft do
    WriteLn(I);
  WriteLn(I);
  for I in Small do
    Write(I, ' ');
  WriteLn;
  for C in Some do
    Write(C, ' ');
  WriteLn;
  for I in Kept do
    Write(I, ' ');
  WriteLn;
end.

(* Output:
1 32 1 2 1 1 32
26 4 8 8 9 8
1 4 32 1 1
26 32 1 32 32 32
4 8 1 32 32 32
26 4 32
5 8 1 8 5
1 32 1 32 1
7
7
1 2 3 
a c 
0 1 2 3 4 5 6 7 
*)
