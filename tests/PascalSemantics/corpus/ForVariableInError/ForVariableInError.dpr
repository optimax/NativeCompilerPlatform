program ForVariableInError;

{ A for or a for-in loop's variable in error, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: The Statements After an
  Undeclared for-in Variable Skipped, as dcc64"): a member no scope declares or an undeclared name's element, E2003, is a
  variable of no type, W1019 in a routine, its bounds not checked, its body bound; a member of a value of a type without
  members, E2671, ends the variable at the dot, as a name no scope declares does (the corpus's ForInUndeclaredVariable).
  Written for these checks. }

type
  TR = record
    F: Integer;
  end;

var
  I: Integer;
  R: TR;
  A: array of Integer;
  S: set of Byte;

procedure Element;
begin
  I := 1;
  for Gone[0] := 1 to 'z' do
    I := 'a';
  I := 'b';
end;

procedure Member;
begin
  I := 1;
  for R.Missing in S do
    I := 'a';
  I := 'b';
end;

procedure MemberTo;
begin
  I := 1;
  for R.Missing := 1 to 2 do
    I := 'a';
  I := 'b';
end;

procedure ElementIn;
begin
  I := 1;
  for Gone[0] in A do
    I := 'a';
  I := 'b';
end;

{ E2671, then as after a name no scope declares. }
procedure Memberless;
begin
  I := 1;
  for I.Y in A do
    I := 'a';
  I := 'b';
end;

procedure MemberlessTo;
begin
  I := 1;
  for I.Y := 1 to 2 do
    I := 'a';
  I := 'b';
end;

begin
  I := 1;
  for R.Missing in A do
    I := 'a';
  I := 'b';
  for Gone[0] in S do
    I := 'd';
  for I.Y in A do
    I := 'e';
  I := 'f';
  begin
    I := 'g';
  end;
end.
