program ForInSetLists;

{ A for-in loop over a bracketed list with a range, a set (TO-DO-PAS "Native Pascal: A for-in Set's Inline Variable and
  Its Elements Beyond 255"), as dcc64 37.0 types its inline variable: Byte for integers, whatever their types, AnsiChar
  for characters, a WideChar variable's too, the first element's own type otherwise (an enumeration, its subrange, a
  Boolean), a set of variables among them too. A set constructor's high bound of 256 is warned of (W1012) and taken as
  255, in a for-in loop, an assignment, a constant and a typed constant. }

{$APPTYPE CONSOLE}

type
  TColor = (Red, Green, Blue);
  TColors = Green..Blue;
  TSmall = 3..9;

const
  Lo = 3;
  K = [250..256];
  KT: set of Byte = [1, 255..256];

var
  T: TSmall;
  W: WideChar;
  S: set of Byte;
  I: Integer;

begin
  for var X in [3..4] do Write(X, ' ', SizeOf(X), ' ', High(X), '; ');
  WriteLn;
  for var X in [7, 3..4] do Write(X, ' ', SizeOf(X), ' ', High(X), '; ');
  WriteLn;
  for var X in [250..255] do Write(X, ' ', SizeOf(X), ' ', High(X), '; ');
  WriteLn;
  for var X in [0..1, 200] do Write(X, ' ', SizeOf(X), ' ', Low(X), '; ');
  WriteLn;
  for var C in ['b'..'c'] do Write(C, ' ', SizeOf(C), ' ', Ord(High(C)), '; ');
  WriteLn;
  for var C in ['z', 'b'..'c'] do Write(C, ' ', SizeOf(C), ' ', Ord(High(C)), '; ');
  WriteLn;
  for var C in [#$41..#$42] do Write(C, ' ', SizeOf(C), '; ');
  WriteLn;
  W := 'x';
  for var C in [W, 'a'..'b'] do Write(C, ' ', SizeOf(C), '; ');
  WriteLn;
  for var E in [Green..Blue] do Write(Ord(E), ' ', SizeOf(E), ' ', Ord(Low(E)), ' ', Ord(High(E)), '; ');
  WriteLn;
  for var E in [TColors(1)..Blue] do Write(Ord(E), ' ', Ord(Low(E)), '; ');
  WriteLn;
  for var F in [False..True] do Write(F, ' ', SizeOf(F), '; ');
  WriteLn;
  for var X in [Lo..Lo + 1] do Write(X, ' ', SizeOf(X), ' ', High(X), '; ');
  WriteLn;
  T := 5;
  for var X in [T..7] do Write(X, ' ', SizeOf(X), ' ', High(X), '; ');
  WriteLn;
  for var X in [Ord('a')..Ord('b')] do Write(X, ' ', SizeOf(X), ' ', High(X), '; ');
  WriteLn;
  for I in [255..256] do Write(I, ' ');
  WriteLn;
  for I in [1, 255..256] do Write(I, ' ');
  WriteLn;
  for I in [3, 254..256] do Write(I, ' ');
  WriteLn;
  for var X in [255..256] do Write(X, ' ');
  WriteLn;
  S := [254..256];
  for I in S do Write(I, ' ');
  WriteLn;
  for I in K do Write(I, ' ');
  WriteLn;
  for I in KT do Write(I, ' ');
  WriteLn;
  S := [5..3];
  WriteLn(S = []);
end.

(* Output:
3 1 255; 4 1 255; 
3 1 255; 4 1 255; 7 1 255; 
250 1 255; 251 1 255; 252 1 255; 253 1 255; 254 1 255; 255 1 255; 
0 1 0; 1 1 0; 200 1 0; 
b 1 255; c 1 255; 
b 1 255; c 1 255; z 1 255; 
A 1; B 1; 
a 1; b 1; x 1; 
1 1 0 2; 2 1 0 2; 
1 1; 2 1; 
FALSE 1; TRUE 1; 
3 1 255; 4 1 255; 
5 1 255; 6 1 255; 7 1 255; 
97 1 255; 98 1 255; 
255 
1 255 
3 254 255 
255 
254 255 
250 251 252 253 254 255 
1 255 
TRUE
*)
