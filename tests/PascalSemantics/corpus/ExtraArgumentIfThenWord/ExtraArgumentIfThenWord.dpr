program ExtraArgumentIfThenWord;

{ A name after the comma before a System routine's argument beyond its last in an if's condition whose value is a Boolean,
  read on as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: What dcc64 Reads After a System Routine's Extra Argument", its
  probes): "'THEN' expected" at the name, then the skip past the routine's end to the next begin, its block the if's
  statement, inside a compound statement too, whose end the skip passes as well. Written for these checks; the lines are
  dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I: Integer; B: Boolean;

procedure Probe;
begin
  begin
    if Odd(I,          True          ) then I := 2;
  end;
  I := 'd';
end;

procedure After;
begin
  I := 'b';
end;

begin
  I := 'z';
end.
