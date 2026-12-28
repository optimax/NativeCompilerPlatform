program ForcedSkipInRepeatEnd;

{ The end of a repeat's statements after a System routine's argument beyond its last, as dcc64 37.0 reads it (TO-DO-PAS
  "Native Pascal: Statement Words Read as Operands, a Skip Inside a repeat, and an Index's E2010 Counted Twice, as
  dcc64", its probes): the next statement an assignment to a Boolean (E2064 at its :=), end right after the call or
  after its semicolon "Expression expected", the end the routine's, and a repeat without until. Written for these
  checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer; S: string; B: Boolean;

procedure E9;
begin
  repeat
    I := Length(S, 1);
    B := I = 'a';
  until B;
  I := 'c';
end;

procedure F1;
begin
  repeat
    I := Length(S, 1)
  end;
  I := 'c';
end;

procedure G1;
begin
  I := 'g';
end;

procedure F2;
begin
  repeat
    I := Length(S, 1);
  end;
  I := 'c';
end;

procedure G2;
begin
  I := 'g';
end;

procedure E10;
begin
  repeat
    I := Length(S, 1);
    I := 'c';
end;

procedure G3;
begin
  I := 'g';
end;

begin
  E9; F1; F2; E10;
  I := 'z';
end.
