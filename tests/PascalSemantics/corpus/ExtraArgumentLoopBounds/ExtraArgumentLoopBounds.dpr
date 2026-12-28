program ExtraArgumentLoopBounds;

{ A System routine's argument beyond its last in a for loop's bound, read on as dcc64 37.0 reads it (TO-DO-PAS "Native
  Pascal: A System Routine's Extra Argument in an Expression, a for Bound or a case Selector, as dcc64", its probes):
  after the "')' expected" at the comma, an operand's E2066, the operand in the call's place, then at the token after it
  E2010 where the loop's variable does not take it, else "'TO' expected", the loop read on from its to or downto (E2081
  for an assignment to the variable in its statement, W1019 for a global variable); a name after the comma "'TO'
  expected" at it in place of the E2066; - after the comma the call's value going on. In the last bound, "'DO' expected"
  there, the statements skipped up to a word that starts one, which is the loop's. Each by dcc64's rule for errors close
  together. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I: Integer; S: string; B: Boolean;

procedure ForStart;
begin
  for I := Length(S,
    1
    )
    to
    2
    do
    I := 'a';
  I := 'a';
end;

procedure ForStartName;
var
  J: Integer;
begin
  for J := Length(S,
    I
    )
    to
    2
    do
    I := 'a';
  I := 'b';
end;

procedure ForStartMinus;
var
  J: Integer;
begin
  for J := Length(S,
    -1
    )
    to
    2
    do
    I := 'a';
  I := 'b';
end;

procedure ForStartDownto;
var
  J: Integer;
begin
  for J := Length(S,
    1
    )
    downto
    2
    do
    I := 'a';
  I := 'b';
end;

procedure ForStartText;
var
  J: Integer;
begin
  for J := Length(S,
    'x'
    )
    to
    2
    do
    I := 'a';
  I := 'b';
end;

procedure ForStartOneLine; var J: Integer; begin for J := Length(S,          1          ) downto 2 do I := 'a'; I := 'b'; end;
procedure ForStartTextOneLine; var J: Integer; begin for J := Length(S,          'x'          ) to 2 do I := 'a'; I := 'b'; end;
procedure ForStartNear; var J: Integer; begin for J := Length(S, 1) to 2 do I := 'a'; I := 'b'; end;

procedure ForEnd;
var
  J: Integer;
begin
  for J := 1 to Length(S,
    1
    )
    do
    I := 'a';
  I := 'b';
  if B then I := 'c';
end;

procedure ForEndBegin;
var
  J: Integer;
begin
  for J := 1 to Length(S,
    1
    )
    do
    begin
      I := 'a';
    end;
  I := 'b';
end;

procedure ForEndName;
var
  J: Integer;
begin
  for J := 1 to Length(S,
    I
    )
    do
    I := 'a';
  I := 'b';
  if B then I := 'c';
end;

procedure ForEndMinus; var J: Integer; begin for J := 1 to Length(S,          -1          ) do I := 'a'; I := 'b'; if B then I := 'c'; end;
procedure ForEndText; var J: Integer; begin for J := 1 to Length(S,          'x'          ) do I := 'a'; I := 'b'; if B then I := 'c'; end;

begin
  ForStart; ForStartName; ForStartMinus; ForStartDownto; ForStartText; ForStartOneLine; ForStartTextOneLine; ForStartNear;
  ForEnd; ForEndBegin; ForEndName; ForEndMinus; ForEndText;
  I := 'z';
end.
