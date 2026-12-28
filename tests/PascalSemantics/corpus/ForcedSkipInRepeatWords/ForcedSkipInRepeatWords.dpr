program ForcedSkipInRepeatWords;

{ A word that starts a statement where a repeat reads its condition after a System routine's argument beyond its last,
  as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: Statement Words Read as Operands, a Skip Inside a repeat, and an
  Index's E2010 Counted Twice, as dcc64", its probes): if a conditional expression ("'ELSE' expected", the false value
  after the skip a repeat statement, a value of no type), begin "Expression expected" and its statements read on, a
  while's statement as directly; in a begin's repeat that repeat's, "'UNTIL' expected" at the begin's end, in a try up
  to its end. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer; S: string; B: Boolean;

procedure E1;
begin
  repeat
    I := Length(S, 1);
    if B then I := 'a';
  until B;
  I := 'c';
end;

procedure E3;
begin
  repeat
    I := Length(S, 1);
    begin I := 'a'; end;
  until B;
  I := 'c';
end;

procedure E4;
begin
  repeat
    I := Length(S, 1)
    if B then I := 'a';
  until B;
  I := 'c';
end;

procedure E6;
begin
  repeat
    while B do I := Length(S, 1);
    I := 'a';
  until B;
  I := 'c';
end;

procedure E7;
begin
  repeat
    begin
      repeat
        I := Length(S, 1);
        I := 'a';
      until B;
      I := 'b';
    end;
  until B;
  I := 'c';
end;

procedure E8;
begin
  repeat
    try
      I := Length(S, 1);
      I := 'a';
    finally
    end;
    I := 'b';
  until B;
  I := 'c';
end;

procedure E9;
begin
  repeat
    I := Length(S, 1);
    B := I = 'a';
  until B;
  I := 'c';
end;

procedure E10;
begin
  repeat
    I := Length(S, 1);
  I := 'c';
end;

begin
  E1; E3; E4; E6; E7; E8; E9; E10;
  I := 'z';
end.
