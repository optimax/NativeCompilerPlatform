program ForInConditionalSkip;

{$APPTYPE CONSOLE}

{ A for-in loop's inline variable of string[N] before an if, which dcc64 37.0 reads as a conditional expression in a for
  loop's last bound's place (TO-DO-PAS "Native Pascal: What dcc64 Still Reads Otherwise After a Broken Property Index
  List", its probes), each on dcc64's line: "'ELSE' expected" at the :=, the tokens skipped up to the next word that starts
  a statement, past the routine's end and the next routine's heading, the false value read after that routine's begin, an
  inline variable there declared in the loop's routine (E2004 for its local's name) and of no value (E2010 'Integer' and
  'procedure, untyped pointer or untyped parameter'), the do wanted after it left out at its column, the tokens skipped up
  to end; the routine after it read as before (X := 'c'). Then a conditional expression whose skip reaches the end of
  file, which dcc64 reads again for the word, "Expression expected" a line further down. }

var
  A: array of string;
  X: Integer;

procedure WithIf;
var
  L: Integer;
begin
  for var M: string[3] in A do
    if X = 0 then X := 1;
  X := 'a';
end;

procedure Next;
begin
  var L: Integer := 1;
  X := 'b';
end;

procedure Third;
begin
  X := 'c';
end;

begin
  X := if X = 0 then X := 1;
  X := 'd';
end.
