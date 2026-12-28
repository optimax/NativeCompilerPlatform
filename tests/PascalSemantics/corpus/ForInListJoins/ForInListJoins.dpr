program ForInListJoins;

{ for-in loops over bracketed lists joined by +, - or *, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: SizeOf of a
  Bracketed List Holding a Variable, and a for-in Over Lists Joined by +, as dcc64"): - or * among them E2015 at the first,
  a variable's list too; the elements of lists joined by + given to the loop's variable as one list's, E2010 naming the
  variable's type and the element's ('Char', 'string', 'Integer', 'Double'). Written for these checks; the lines are
  dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TE3 = (A0, A1, A2);

var
  I: Integer;
  C: Char;
  E: TE3;
  V: Integer;

begin
  V := 4;
  for I in [1] - [1] do Write(' ', I);
  for I in [1] * [1] do Write(' ', I);
  for I in [2] + [1] * [3] do Write(' ', I);
  for I in [1, 2] - [2] + [3] do Write(' ', I);
  for I in [V, 2] - [2] do Write(' ', I);
  for I in [1] + ['a'] do Write(' ', I);
  for C in ['a'] + ['bc'] do Write(' ', C);
  for E in [A2] + [1] do Write(' ', Ord(E));
  for C in ['a'] + [1] do Write(' ', C);
  for I in [2.5] + [1] do Write(' ', I);
  WriteLn(V);
end.
