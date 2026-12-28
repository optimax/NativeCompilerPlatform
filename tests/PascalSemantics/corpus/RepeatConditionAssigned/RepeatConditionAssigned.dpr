program RepeatConditionAssigned;

{ A := after a repeat's condition, read as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: Statement Words Read as
  Operands, a Skip Inside a repeat, and an Index's E2010 Counted Twice, as dcc64", its probes): the condition the left
  side of an assignment, E2064 at the := (E2012 where it is no Boolean, the E2064 then left out), E2015 at the token
  after it, the statement read on from there bound only where it is an assignment, a statement after it without its
  semicolon E2066. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer; S: string; B: Boolean;

procedure K1;
begin
  repeat
    I := 1;
  until B :=            True;
  I := 'c';
end;

procedure K2;
begin
  repeat
    I := 1;
  until J :=            True;
  I := 'c';
end;

procedure K4;
begin
  repeat
    I := 1;
  until B :=            I = 'a';
  I := 'c';
end;

procedure K5;
begin
  repeat
    I := 1;
  until J                 :=            True;
  I := 'c';
end;

procedure K6;
begin
  repeat
    I := 1;
  until B :=            True
  I := 'c';
end;

begin
  K1; K2; K4; K5; K6;
  I := 'z';
end.
