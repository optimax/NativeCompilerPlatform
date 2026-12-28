program ForInListErrors;

{ A for-in loop's bracketed list of ordinals without a range is an array of the list's own type (TO-DO-PAS "Native
  Pascal: for-in Over a Bracketed List of Integers"): dcc64 37.0's E2010 for an element of another kind, W1012 for a
  constant beyond the loop's variable's type, and nothing for an empty list. }

{$APPTYPE CONSOLE}

type
  TColor = (Red, Green, Blue);

var
  B: Byte;
  I: Integer;
  C: Char;
  E: TColor;

begin
  for B in [9, 300] do Write(B);
  for I in [1, 'a'] do Write(I);
  for C in ['a', 66] do Write(C);
  for E in [Red, 1] do Write(Ord(E));
  for B in [] do Write(B);
  for B in [255, 0] do Write(B);
end.
