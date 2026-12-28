program TypedSetConstants;
{ Typed constants and initialized variables of set types (TO-DO-PAS "Native Pascal: The Reference's Smaller Gaps"), as
  Delphi's: a set held in an integer and one held in bytes (set of Char, set of a subrange of 200 values), with in, the
  set operators, comparisons, Include and Exclude, a procedure's own typed constant and a global initialized variable. }
type
  TSuit = (Clubs, Diamonds, Hearts, Spades);
  TSuits = set of TSuit;
  TSmall = 1..200;
const
  Red: TSuits = [Diamonds, Hearts];
  Digits: set of Char = ['0'..'9'];
  Squares: set of TSmall = [1, 4, 9, 16, 25, 36, 49, 64, 81, 100, 121, 144, 169, 196];
  None: TSuits = [];
var
  Black: TSuits = [Clubs, Spades];
  Hand: TSuits;
  S: TSuit;
  C: Char;
  I, Count: Integer;

procedure ShowSuits(const Title: string; Suits: TSuits);
var
  S: TSuit;
begin
  Write(Title, ':');
  for S in Suits do Write(' ', Ord(S));
  WriteLn;
end;

function Vowel(C: Char): Boolean;
const
  Vowels: set of Char = ['a', 'e', 'i', 'o', 'u'];
begin
  Result := C in Vowels;
end;

begin
  for S := Low(TSuit) to High(TSuit) do
    if S in Red then WriteLn(Ord(S), ' is red') else WriteLn(Ord(S), ' is not red');
  ShowSuits('red', Red);
  ShowSuits('black', Black);
  ShowSuits('all', Red + Black);
  ShowSuits('red but hearts', Red - [Hearts]);
  ShowSuits('red and diamonds', Red * [Diamonds, Spades]);
  ShowSuits('none', None);
  WriteLn('red and black are all: ', Red + Black = [Clubs..Spades]);
  WriteLn('diamonds within red: ', [Diamonds] <= Red);
  Hand := Red;
  Include(Hand, Spades);
  Exclude(Hand, Diamonds);
  ShowSuits('hand', Hand);
  Include(Black, Hearts);
  ShowSuits('black and hearts', Black);
  Count := 0;
  for C := 'a' to 'z' do
    if C in Digits then Inc(Count);
  for C := '0' to '9' do
    if C in Digits then Inc(Count);
  WriteLn('digits ', Count);
  Write('vowels:');
  for C in ['a', 'b', 'e', 'k', 'u'] do
    if Vowel(C) then Write(' ', C);
  WriteLn;
  Count := 0;
  for I := 1 to 200 do
    if I in Squares then Inc(Count);
  WriteLn('squares ', Count, ' ', 144 in Squares, ' ', 145 in Squares);
end.
(* Output:
0 is not red
1 is red
2 is red
3 is not red
red: 1 2
black: 0 3
all: 0 1 2 3
red but hearts: 1
red and diamonds: 1
none:
red and black are all: TRUE
diamonds within red: TRUE
hand: 2 3
black and hearts: 0 2 3
digits 10
vowels: a e u
squares 14 TRUE FALSE
*)
