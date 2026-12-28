program ForInOrdinalLists;

{ A for-in loop over a bracketed list of ordinals (TO-DO-PAS "Native Pascal: for-in Over a Bracketed List of Integers"),
  as dcc64 37.0 goes over it: without a range, the list's elements in their order, duplicates kept, values outside 0 to
  255 too, of integers, characters, enumerations and Booleans, an inline variable of the list's type (Integer, Int64 where
  a value needs it, Char, the enumeration); with a range, a set, each value once in ascending order. }

{$APPTYPE CONSOLE}

type
  TColor = (Red, Green, Blue);

var
  I: Integer;
  B: Byte;
  C: Char;
  A: AnsiChar;
  E: TColor;
  F: Boolean;
  W: Word;
  L: Int64;

begin
  for I in [20, 10, 0, 10] do Write(I, ' ');
  WriteLn;
  for I in [0, 10, -10, 300] do Write(I, ' ');
  WriteLn;
  for I in [5] do Write(I, ' ');
  WriteLn;
  for I in [3, 1..2, 7] do Write(I, ' ');
  WriteLn;
  for I in [7, 3..5] do Write(I, ' ');
  WriteLn;
  for B in [9, 2, 2, 250] do Write(B, ' ');
  WriteLn;
  for W in [1000, 7, 65535] do Write(W, ' ');
  WriteLn;
  for L in [5000000000, -1, 2] do Write(L, ' ');
  WriteLn;
  for C in ['c', 'a', 'b', 'a'] do Write(C, ' ');
  WriteLn;
  for C in ['x', 'a'..'c'] do Write(C, ' ');
  WriteLn;
  for A in ['z', 'y'] do Write(A, ' ');
  WriteLn;
  for E in [Blue, Red, Blue] do Write(Ord(E), ' ');
  WriteLn;
  for E in [Green..Blue, Red] do Write(Ord(E), ' ');
  WriteLn;
  for F in [True, False, True] do Write(F, ' ');
  WriteLn;
  for I in [Ord('b'), Ord('a')] do Write(I, ' ');
  WriteLn;
  for I in [High(Integer), Low(Integer)] do Write(I, ' ');
  WriteLn;
  for var X in [20, 300, 7] do Write(X, ' ', SizeOf(X), '; ');
  WriteLn;
  for var Y in [20, 5000000000] do Write(Y, ' ', SizeOf(Y), '; ');
  WriteLn;
  for var Z in [7, 9] do Write(Z, ' ', SizeOf(Z), '; ');
  WriteLn;
  for var K in ['q', 'b'] do Write(K, ' ', SizeOf(K), '; ');
  WriteLn;
  for var V in [Blue, Red] do Write(Ord(V), ' ', SizeOf(V), '; ');
  WriteLn;
end.

(* Output:
20 10 0 10 
0 10 -10 300 
5 
1 2 3 7 
3 4 5 7 
9 2 2 250 
1000 7 65535 
5000000000 -1 2 
c a b a 
a b c x 
z y 
2 0 2 
0 1 2 
TRUE FALSE TRUE 
98 97 
2147483647 -2147483648 
20 4; 300 4; 7 4; 
20 8; 5000000000 8; 
7 4; 9 4; 
q 2; b 2; 
2 1; 0 1; 
*)
