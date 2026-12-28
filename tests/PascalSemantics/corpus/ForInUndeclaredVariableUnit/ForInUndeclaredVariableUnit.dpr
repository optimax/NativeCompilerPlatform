unit ForInUndeclaredVariableUnit;

{ A for loop whose variable is a name no scope declares and a dot after it, in a unit's routine, initialization and
  finalization, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: The Statements After an Undeclared for-in Variable
  Skipped, as dcc64"): W1019 in the routine and in finalization, not in initialization. Written for these checks. }

interface

procedure P;

implementation

var
  I: Integer;
  A: array of Integer;

procedure P;
begin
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

initialization
  I := 1;
  for Gone.X in A do
    I := 'e';
  I := 'f';
  begin
    I := 'g';
  end;
finalization
  I := 1;
  for Gone.X in [1, 2] do
    I := 'h';
  I := 'i';
end.
