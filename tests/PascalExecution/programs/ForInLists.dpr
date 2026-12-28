program ForInLists;
{ A bracketed list in a for-in loop (TO-DO-PAS "Native Pascal: The Reference's Smaller Gaps" and "Native Pascal: for-in
  Over a Bracketed List of Integers"), as dcc64 37.0 takes it: an array of strings, in the list's order, its elements
  variables and expressions too, of the loop variable's string type (a byte string's, a short string's) where it has one;
  an array of reals; an array of ordinals, characters and enumerations among them, in the list's order, a string variable
  given each character; a set, each value once in ascending order, where the list has a range. }
type
  TColor = (Red, Green, Blue);
var
  S, Name: string;
  A: AnsiString;
  W: string[3];
  R, Sum: Double;
  I: Integer;
  C: Char;
  Color: TColor;

function Shout(const Text: string): string;
begin
  Result := Text + '!';
end;

begin
  Name := 'world';
  for S in ['hello', Name, Shout('hey'), 'a' + 'b'] do WriteLn('string ', S);
  for A in ['one', 'two'] do WriteLn('AnsiString ', A, ' ', Length(A));
  for W in ['abcdef', 'xy'] do WriteLn('string[3] ', W);
  Sum := 0;
  for R in [1.5, 2, 0.25] do Sum := Sum + R;
  WriteLn('reals ', Sum:0:2);
  for I in [5, 1, 3, 1, 7..8] do Write(' ', I);
  WriteLn;
  for C in ['z', 'a', 'm'] do Write(C);
  WriteLn;
  for S in ['y', 'x'] do Write('[', S, ']');
  WriteLn;
  for Color in [Blue, Red] do WriteLn('color ', Ord(Color));
  for var V in ['inline', 'loop'] do WriteLn('var ', V);
  for S in ['first', 'second', 'third'] do
  begin
    if S = 'third' then Break;
    if S = 'first' then Continue;
    WriteLn('after continue ', S);
  end;
end.
(* Output:
string hello
string world
string hey!
string ab
AnsiString one 3
AnsiString two 3
string[3] abc
string[3] xy
reals 3.75
 1 3 5 7 8
zam
[y][x]
color 2
color 0
var inline
var loop
after continue second
*)
