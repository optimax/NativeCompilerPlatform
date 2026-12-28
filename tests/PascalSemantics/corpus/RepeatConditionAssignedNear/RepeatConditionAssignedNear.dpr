program RepeatConditionAssignedNear;

{ A := after a repeat's condition near it, read as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: Statement Words Read
  as Operands, a Skip Inside a repeat, and an Index's E2010 Counted Twice, as dcc64", its probes): E2064 at the :=, or
  E2012 where the condition is no Boolean, the errors after them left out by dcc64's rule for errors close together,
  the := on the next line too, the statements after it read on. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer; S: string; B: Boolean;

procedure H1;
begin
  repeat
    I := 1;
  until B := I = 'a';
  I := 'c';
end;

procedure H2;
begin
  repeat
    I := 1;
  until J := 2;
  I := 'c';
end;

procedure H3;
begin
  repeat
    I := 1;
  until B
    := True;
  I := 'c';
end;

begin
  H1; H2; H3;
  I := 'z';
end.
