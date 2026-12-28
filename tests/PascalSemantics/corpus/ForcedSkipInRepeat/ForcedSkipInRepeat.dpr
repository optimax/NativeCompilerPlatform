program ForcedSkipInRepeat;

{ A System routine's argument beyond its last in a repeat's statements, its error's skip read as dcc64 37.0 reads it
  (TO-DO-PAS "Native Pascal: Statement Words Read as Operands, a Skip Inside a repeat, and an Index's E2010 Counted
  Twice, as dcc64", its probes): the skip stops after the semicolon, or at until, which the repeat takes, its until
  otherwise missing without a diagnostic and its condition read from the next statement (E2012, the block's "'END'
  expected" at the until after it); in an if's statement as directly; an inner repeat's its own; in a begin or a case
  in the repeat up to its end, "'UNTIL' expected" there, the end the routine's. Written for these checks; the lines are
  dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer; S: string; B: Boolean;

procedure R1;
begin
  repeat
    I := Length(S, 1);
    I := 'a';
  until I = 'b';
  I := 'c';
end;

procedure R2;
begin
  repeat
    begin
      I := Length(S, 1);
      I := 'a';
    end;
    I := 'b';
  until B;
  I := 'c';
end;

procedure R3;
begin
  repeat
    I := Length(S, 1);
  until B;
  I := 'c';
end;

procedure R4;
begin
  repeat
    if B then I := Length(S, 1);
    I := 'a';
  until B;
  I := 'c';
end;

procedure R5;
begin
  repeat
    repeat
      I := Length(S, 1);
    until B;
    I := 'a';
  until B;
  I := 'c';
end;

procedure R6;
begin
  repeat
    I := Length(S, 1)
  until 'x';
  I := 'c';
end;

procedure R7;
begin
  begin
    repeat
      I := Length(S, 1);
    until B;
    I := 'a';
  end;
  I := 'c';
end;

procedure R8;
begin
  repeat
    case I of
      1: I := Length(S, 1);
    end;
    I := 'a';
  until B;
  I := 'c';
end;

begin
  R1; R2; R3; R4; R5; R6; R7; R8;
  I := 'z';
end.
