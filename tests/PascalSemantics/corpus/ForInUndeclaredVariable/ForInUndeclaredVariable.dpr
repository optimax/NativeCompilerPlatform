program ForInUndeclaredVariable;

{ A for loop whose variable is a name no scope declares and a dot after it, as dcc64 37.0 reads it (TO-DO-PAS "Native
  Pascal: The Statements After an Undeclared for-in Variable Skipped, as dcc64"): E2003, W1019 in a routine, E2029 "':='
  expected" at the name after the dot, the first bound read from that name on (X in A), E2015 or "'TO' expected" at the
  token after it, the tokens up to to, downto, end or a word that starts a statement skipped, and the last bound read
  there: "Expression expected" at begin or end, a word's statement in its place, "'DO' expected" after it and the tokens
  from there skipped up to the next word or end; more in the corpus's ForUndeclaredVariableBounds. Written for these
  checks. }

var
  I: Integer;
  B: Boolean;
  O: TObject;
  A: array of Integer;

{ Skipped up to end, which ends the routine. }
procedure ToEnd;
begin
  I := 1;
  for Gone.X in A do
    I := 'a';
  I := 'b';
end;

{ Skipped up to begin, whose statement is the loop's. }
procedure ToBegin;
begin
  I := 1;
  for Gone.X in A do
    I := 'a';
  I := 'b';
  begin
    I := 'c';
  end;
  I := 'd';
end;

{ A word's statement in the last bound's place, "'DO' expected" after it unless close to its own error. }
procedure WhileWord;
begin
  I := 1;
  for Gone.X in A do
    I := 'a';
  while B do I := 'c';
  I := 'd';
  begin
    I := 'f';
  end;
  I := 'g';
end;

procedure CaseWord;
begin
  I := 1;
  for Gone.X in A do
    I := 'a';
  case I of
    1: I := 'b';
  end;
  I := 'c';
  begin
    I := 'd';
  end;
end;

procedure TryWord;
begin
  I := 1;
  for Gone.X in A do
    I := 'a';
  try I := 'b'; finally end;
  I := 'c';
end;

procedure RepeatWord;
begin
  I := 1;
  for Gone.X in A do
    I := 'a';
  repeat
    I := 'c';
  until B;
  I := 'd';
  repeat
    I := 'e';
  until B;
  I := 'g';
end;

procedure RaiseWord;
begin
  I := 1;
  for Gone.X in A do
    I := 'a';
  raise O;
  I := 'c';
end;

procedure WithWord;
begin
  I := 1;
  for Gone.X in A do
    I := 'a';
  with B do
    I := 'b';
  I := 'c';
end;

begin
  I := 'm';
end.
