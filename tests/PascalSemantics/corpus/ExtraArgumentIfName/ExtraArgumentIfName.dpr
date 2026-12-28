program ExtraArgumentIfName;

{ A name after the comma before a System routine's argument beyond its last in an if's condition, read on as dcc64 37.0
  reads it (TO-DO-PAS "Native Pascal: What dcc64 Reads After a System Routine's Extra Argument", its probes): the condition
  ends before the name, no E2066, E2012 at it; the tokens from the comma skipped past the routine's end, the next routine's
  heading and its var section (J undeclared in its block, which is the if's statement), the routine after it read as an
  anonymous method's statement (E2070 at its name), the program's end E2671, the end of file's "'END' expected" and "';'
  expected". Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I: Integer; S: string;

procedure Probe;
begin
  if Length(S,          I          ) = 0 then I := 2;
  I := 'a';
end;

procedure Second;
var
  J: Integer;
begin
  J := 'c';
end;

procedure After;
begin
  I := 'b';
end;

begin
  I := 'z';
end.
