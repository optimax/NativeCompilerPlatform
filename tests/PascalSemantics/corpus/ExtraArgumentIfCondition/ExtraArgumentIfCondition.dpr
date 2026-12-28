program ExtraArgumentIfCondition;

{ A System routine's argument beyond its last in an if's condition, read on as dcc64 37.0 reads it (TO-DO-PAS "Native
  Pascal: What dcc64 Reads After a System Routine's Extra Argument", its probes): after the "')' expected" at the comma
  before it and the E2066 at the literal after it, the condition goes on with the literal's type to the parenthesis,
  E2012 there; the tokens from the comma skipped up to a word that starts a statement, past the routine's end and the
  next routine's heading, whose begin's block is the if's statement; the routines after read as statements of the first,
  the program's end. E2671, the end of file's "'END' expected" and "';' expected". Written for these checks; the lines
  are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I: Integer; S: string;

procedure Probe;
begin
  if Length(S,          1          ) = 0 then I := 2;
  I := 'a';
end;

procedure After;
begin
  I := 'b';
end;

begin
  I := 'z';
end.
