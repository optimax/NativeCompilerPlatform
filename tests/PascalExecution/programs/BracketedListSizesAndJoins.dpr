program BracketedListSizesAndJoins;

{$APPTYPE CONSOLE}

{ SizeOf of a bracketed list that holds a variable, and for-in loops over bracketed lists joined by +, as dcc64 37.0 gives
  them (TO-DO-PAS "Native Pascal: SizeOf of a Bracketed List Holding a Variable, and a for-in Over Lists Joined by +, as
  dcc64"): the size of a set of all of the first element's type's values, 32 of an integer or a character whatever its
  range, an enumeration's, a Boolean's and a subrange's of an enumeration their own bytes; a join goes over one dynamic
  array of the lists' elements in their order, duplicates kept, of integers beyond 0 to 255 too, of characters, of an
  enumeration, of variables, of empty lists; in parentheses, with a set or a set constant, a set's in ascending order.
  The output is dcc64's. }

uses
  System.SysUtils;

type
  TE3 = (A0, A1, A2);
  TE40 = (B0, B1, B2, B3, B4, B5, B6, B7, B8, B9, B10, B11, B12, B13, B14, B15, B16, B17, B18, B19,
    B20, B21, B22, B23, B24, B25, B26, B27, B28, B29, B30, B31, B32, B33, B34, B35, B36, B37, B38, B39);
  TSubE = B5..B10;
  TSub = 10..20;
  THigh = 100..120;
  TS40 = set of TE40;
  TBytes = set of Byte;

const
  K = [2] + [1];

procedure Sizes;
var
  V: Integer;
  C: Char;
  AC: AnsiChar;
  B: Boolean;
  E3: TE3;
  E40: TE40;
  SE: TSubE;
  SB: Byte;
  Sub: TSub;
  Hi: THigh;
  W: Word;
begin
  V := 1; C := 'a'; AC := 'b'; B := True; E3 := A1; E40 := B39; SE := B7; SB := 3; Sub := 12; Hi := 110; W := 5;
  WriteLn('[V] ', SizeOf([V]));
  WriteLn('[1, V] ', SizeOf([1, V]));
  WriteLn('[V..200] ', SizeOf([V..200]));
  WriteLn('([V]) ', SizeOf(([V])));
  WriteLn('[C] ', SizeOf([C]));
  WriteLn('[AC] ', SizeOf([AC]));
  WriteLn('[B] ', SizeOf([B]));
  WriteLn('[E3] ', SizeOf([E3]));
  WriteLn('[E40] ', SizeOf([E40]));
  WriteLn('TS40 ', SizeOf(TS40));
  WriteLn('[SE] ', SizeOf([SE]));
  WriteLn('[SB] ', SizeOf([SB]));
  WriteLn('[Sub] ', SizeOf([Sub]));
  WriteLn('[Hi] ', SizeOf([Hi]));
  WriteLn('[W] ', SizeOf([W]));
  WriteLn('[B0, E40] ', SizeOf([B0, E40]));
  WriteLn('[Succ(V)] ', SizeOf([Succ(V)]));
  WriteLn('[V + 1] ', SizeOf([V + 1]));
end;

procedure Joins;
var
  I: Integer;
  BY: Byte;
  C: Char;
  E: TE3;
  V: Integer;
  S: TBytes;
begin
  V := 7;
  S := [4, 9];
  Write('[2] + [1]:'); for I in [2] + [1] do Write(' ', I); WriteLn;
  Write('[3, 1] + [1]:'); for I in [3, 1] + [1] do Write(' ', I); WriteLn;
  Write('[V] + [1]:'); for I in [V] + [1] do Write(' ', I); WriteLn;
  Write('[1] + [2, V]:'); for I in [1] + [2, V] do Write(' ', I); WriteLn;
  Write('[''b''] + [''a'']:'); for C in ['b'] + ['a'] do Write(' ', C); WriteLn;
  Write('[A2] + [A0]:'); for E in [A2] + [A0] do Write(' ', Ord(E)); WriteLn;
  Write('[2] + [1] + [3]:'); for I in [2] + [1] + [3] do Write(' ', I); WriteLn;
  Write('[] + [1]:'); for I in [] + [1] do Write(' ', I); WriteLn;
  Write('[2] + []:'); for I in [2] + [] do Write(' ', I); WriteLn;
  Write('[1] + [] + [2]:'); for I in [1] + [] + [2] do Write(' ', I); WriteLn;
  Write('[5, 5] + [5]:'); for I in [5, 5] + [5] do Write(' ', I); WriteLn;
  Write('[300] + [1]:'); for I in [300] + [1] do Write(' ', I); WriteLn;
  Write('[-1] + [1]:'); for I in [-1] + [1] do Write(' ', I); WriteLn;
  Write('Byte [2] + [1]:'); for BY in [2] + [1] do Write(' ', BY); WriteLn;
  Write('var [3] + [1]:'); for var X in [3] + [1] do Write(' ', X); WriteLn;
  Write('var [A2] + [A0, A1]:'); for var Y in [A2] + [A0, A1] do Write(' ', Ord(Y)); WriteLn;
  Write('var [''x''] + [''yz'']:'); for var Z in ['x'] + ['yz'] do Write(' ', Z); WriteLn;
  Write('([2] + [1]):'); for I in ([2] + [1]) do Write(' ', I); WriteLn;
  Write('K:'); for I in K do Write(' ', I); WriteLn;
  Write('S + [2]:'); for I in S + [2] do Write(' ', I); WriteLn;
  Write('[1..3] + [5]:'); for I in [1..3] + [5] do Write(' ', I); WriteLn;
  Write('[5] + [1..3]:'); for I in [5] + [1..3] do Write(' ', I); WriteLn;
  Write('[3, 1, 1]:'); for I in [3, 1, 1] do Write(' ', I); WriteLn;
end;

begin
  try
    Sizes;
    Joins;
  except
    on E: Exception do WriteLn('Exception ', E.Message);
  end;
end.

(* Output:
[V] 32
[1, V] 32
[V..200] 32
([V]) 32
[C] 32
[AC] 32
[B] 1
[E3] 1
[E40] 5
TS40 8
[SE] 2
[SB] 32
[Sub] 32
[Hi] 32
[W] 32
[B0, E40] 5
[Succ(V)] 32
[V + 1] 32
[2] + [1]: 2 1
[3, 1] + [1]: 3 1 1
[V] + [1]: 7 1
[1] + [2, V]: 1 2 7
['b'] + ['a']: b a
[A2] + [A0]: 2 0
[2] + [1] + [3]: 2 1 3
[] + [1]: 1
[2] + []: 2
[1] + [] + [2]: 1 2
[5, 5] + [5]: 5 5 5
[300] + [1]: 300 1
[-1] + [1]: -1 1
Byte [2] + [1]: 2 1
var [3] + [1]: 3 1
var [A2] + [A0, A1]: 2 0 1
var ['x'] + ['yz']: x yz
([2] + [1]): 1 2
K: 1 2
S + [2]: 2 4 9
[1..3] + [5]: 1 2 3 5
[5] + [1..3]: 1 2 3 5
[3, 1, 1]: 3 1 1
*)
