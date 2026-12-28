program ForcedSkipInRepeatCondition;

{ The statement after a System routine's argument beyond its last in a repeat's statements read as the repeat's
  condition, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: Statement Words Read as Operands, a Skip Inside a
  repeat, and an Index's E2010 Counted Twice, as dcc64", its probes): a name and its := (E2012, the E2064 and E2015
  after it left out by dcc64's rule for errors close together), a Boolean, a call, a value over two lines, a semicolon
  far after the call; until right after the skip taken, a statement after its condition without a semicolon E2066.
  Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer; S: string; B: Boolean;

procedure Q1;
begin
  repeat
    I := Length(S, 1)                ;
    I := 'a';
  until I = 'b';
  I := 'c';
end;

procedure Q2;
begin
  repeat
    I := Length(S, 1);
    B;
  until B;
  I := 'c';
end;

procedure Q3;
begin
  repeat
    I := Length(S, 1);
    J := 2;
    I := 'a';
  until B;
  I := 'c';
end;

procedure Q4;
begin
  repeat
    I := Length(S, 1);
    WriteLn(I);
  until B;
  I := 'c';
end;

procedure Q5;
begin
  repeat
    I := Length(S, 1);
    B
    ;
  until B;
  I := 'c';
end;

procedure Q6;
begin
  repeat
    I := Length(S, 1);
    B or
    B;
    I := 'a';
  until B;
  I := 'c';
end;

procedure Q7;
begin
  repeat
    I := Length(S, 1);
  until B
  I := 'c';
  I := 'd';
end;

begin
  Q1; Q2; Q3; Q4; Q5; Q6; Q7;
  I := 'z';
end.
