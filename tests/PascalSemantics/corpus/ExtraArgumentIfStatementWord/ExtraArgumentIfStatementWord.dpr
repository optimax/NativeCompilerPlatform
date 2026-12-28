program ExtraArgumentIfStatementWord;

{ A System routine's argument beyond its last in an if's condition, the skip from the comma before it stopping at a word
  that starts a statement, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: What dcc64 Reads After a System Routine's
  Extra Argument", its probes): a begin's block the if's statement, with the else after it; a while, a repeat, a case or a
  begin after the if's own statement taken in its place; the statements after them read, nothing skipped further; in
  parentheses and in another call's arguments too. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I: Integer; S: string; B: Boolean;

procedure BlockElse;
begin
  if Length(S, 1) = 0 then
  begin
    I := 2;
  end
  else
    I := 'c';
  I := 'a';
end;

procedure WhileAfter;
begin
  if Length(S, 1) = 0 then
    while B do
      I := 'c';
  I := 'a';
end;

procedure RepeatAfter;
begin
  if Length(S, 1) = 0 then I := 2;
  repeat
    I := 'c';
  until True;
  I := 'a';
end;

procedure CaseAfter;
begin
  if Length(S, 1) = 0 then I := 2;
  case I of
    1: I := 'c';
  end;
  I := 'a';
end;

procedure BlockAfter;
begin
  if Length(S, 1) = 0 then I := 2;
  begin
    I := 'c';
  end;
  I := 'a';
end;

procedure Parenthesized;
begin
  if (Length(S, 1) = 0) then I := 2;
  begin
    I := 'c';
  end;
end;

procedure InArguments;
begin
  if Odd(Length(S, 1)) then I := 2;
  begin
    I := 'c';
  end;
end;

begin
  BlockElse; WhileAfter; RepeatAfter; CaseAfter; BlockAfter; Parenthesized; InArguments;
  I := 'z';
end.
