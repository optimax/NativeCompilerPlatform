program ForInStringLengthBounds;

{$APPTYPE CONSOLE}

{ A for-in loop's inline variable of string[N] (for var M: string[3] in A do), which dcc64 37.0 reads as a for loop whose
  start value is the [3] in A, where an if or a to comes first (TO-DO-PAS "Native Pascal: What dcc64 Reads After a Broken
  Property Index List", its probes), each on dcc64's line: E2032; a to after X := X the loop's to, the start value of the
  variable's type string (E2010 'string' and 'Boolean' at the to), its last bound's error left out within 10 columns, its
  statement read (X := 4 no error); an if a conditional expression in the last bound's place, "'ELSE' expected" at the :=,
  the tokens skipped up to the next word that starts a statement (X := 'a' no error), the false value read after it, the
  while's condition (E2010 'Integer' and 'Boolean' for the two values), the while's do the loop's, its statement the
  loop's; with a downto too. }

var
  A: array of string;
  X: Integer;

procedure WithTo;
begin
  for var M: string[3] in A do
    X := X to 3 do X := 4;
  X := 'b';
end;

procedure WithDownTo;
begin
  for var M: string[3] in A do
    X := 1 downto 'z' do
      X := 'c';
  X := 'd';
end;

procedure WithIf;
begin
  for var M: string[3] in A do
    if X = 0 then X := 1;
  X := 'a';
  while X < 1 do
    X := 'e';
  X := 'f';
end;

begin
end.
