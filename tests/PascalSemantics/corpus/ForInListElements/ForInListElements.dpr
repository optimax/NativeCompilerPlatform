program ForInListElements;

{ A for-in loop's bracketed list given to its variable as dcc64 37.0 gives it (TO-DO-PAS "Native Pascal: A for-in List's
  Later Element of Another Type, and E2226 After Too Many Errors, as dcc64"): once it has read the whole list, each
  element in its order as an assignment's value to the variable, E2010 naming the variable's type and the element's,
  E1012 or W1012 for a constant beyond the variable's bounds, all where its reading is, at the token after the list, so
  that its flood control lets the first error through and one after a warning. A Variant takes every element. Written
  for these checks. }

{$APPTYPE CONSOLE}

type
  TColor = (Red, Green, Blue);
  TWarm = Red..Green;
  TLetters = 'a'..'f';

  TThing = class
    procedure Walk;
  end;

var
  C: Char;
  N: Integer;

{ The variable's type first, the element's second: the list's own type does not decide them. }
procedure Named;
var
  A: AnsiChar;
  I: Integer;
  S: string;
  E: TColor;
  D: Double;
begin
  for A in ['a', 1, 2, 3, 4, 5, 6, 7] do
    WriteLn(A);
  for I in ['a', 1, 2, 3, 4, 5, 6, 7] do
    WriteLn(I);
  for S in ['a', 'bc', 1, 'd', 2, 3, 4, 5, 6, 7] do
    WriteLn(S);
  for E in [Red, 1, 2, 3, 4, 5, 6, 7] do
    WriteLn(Ord(E));
  for D in [1.5, 'a', 2, 3, 4, 5, 6, 'x'] do
    WriteLn(D);
  for I in [1, 2.5, 'a', 3, 4, 5, 6, 7, 'b'] do
    WriteLn(I);
  for C in ['a', True, 2, 3, 4, 5, 6, 7, 'b'] do
    WriteLn(C);
  for I in ['a', 'b'] do
    WriteLn(I);
end;

{ A warning between two errors: each passes the flood control; one after another warning is left out. }
procedure Warned;
var
  B: Byte;
begin
  for B in [1, 'a', 300, 'b', 2, 3, 4, 5, 6, 'x'] do
    WriteLn(B);
  for B in [1, 300, 2, 400, 'a', 3, 500] do
    WriteLn(B);
  for B in [1, 'a', 300, 'b', 400, 'c'] do
    WriteLn(B);
end;

{ A list over several lines: on the line of the token after it. }
procedure Lines;
begin
  for C in ['a',
    1,
    'b',
    2]
    do
    WriteLn(C);
end;

{ Bounds: E1012 for a character's and an enumeration's subrange, W1012 for an integer's; an object's type first. }
procedure Bounds;
var
  L: TLetters;
  W: TWarm;
  O: TObject;
  P: TInterfacedObject;
begin
  for L in ['a', 'z', 'b'] do
    WriteLn(L);
  for W in [Red, Blue] do
    WriteLn(Ord(W));
  P := nil;
  for O in [P, nil, 5] do
    WriteLn(O = nil);
end;

{ A Variant takes every element. }
procedure Variants;
var
  V: Variant;
begin
  for V in [1, 'a', 2.5, 'bc'] do
    WriteLn(V);
end;

procedure TThing.Walk;
begin
  for C in [1, 'a', 2, 3, 4, 5, 6, 7, 'b', 'c', 'd'] do
    WriteLn(C);
end;

begin
  for C in ['a', 1, 2, 3, 4, 5, 6, 7] do
    WriteLn(C);
  for N in ['a', 1, 2, 3, 4, 5, 6, 7] do
    WriteLn(N);
end.
