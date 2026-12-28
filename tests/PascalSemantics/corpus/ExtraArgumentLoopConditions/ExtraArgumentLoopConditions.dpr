program ExtraArgumentLoopConditions;

{ A System routine's argument beyond its last in a while's or a repeat's condition, the whole of which is the call, read
  on as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: What dcc64 Reads After a System Routine's Extra Argument", its
  probes): after the "')' expected" at the comma before it, a name after the comma ends the condition, E2012 at it where
  the call's value is no Boolean, else "'DO' expected"; a literal or a parenthesis, after its E2066, the value going on
  with its type to the parenthesis, E2012 there, else "'DO' expected"; then the tokens skipped up to a word that starts a
  statement, the while's statement, or end. A repeat's condition alike, but a name after its comma starts a statement
  (E2066, E2014). Each by dcc64's rule for errors close together. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I: Integer; S: string; B: Boolean;

procedure WhileConstant; begin while Length(S,          1          ) = 0 do I := 2; I := 'a'; end;
procedure WhileName; begin while Length(S,          I          ) = 0 do I := 2; I := 'a'; end;
procedure WhileNameNear; begin while Length(S, I) = 0 do I := 2; I := 'a'; end;
procedure WhileBooleanName; begin while Odd(I,          B          ) do I := 2; I := 'a'; end;
procedure WhileBoolean; begin while Odd(I,          (B)          ) do I := 2; I := 'a'; end;
procedure RepeatConstant; begin repeat I := 2; until Length(S,          1          ) = 0; I := 'a'; end;
procedure RepeatName; begin repeat I := 2; until Odd(I,          I          ); I := 'a'; end;

procedure WhileBlock;
begin
  while Length(S, 1) = 0 do
  begin
    I := 'c';
  end;
  I := 'd';
end;

procedure WhileThenWith;
begin
  while Length(S, 1) = 0 do I := 2;
  with S do
    I := 'c';
end;

begin
  WhileConstant; WhileName; WhileNameNear; WhileBooleanName; WhileBoolean; RepeatConstant; RepeatName; WhileBlock;
  WhileThenWith;
  I := 'z';
end.
