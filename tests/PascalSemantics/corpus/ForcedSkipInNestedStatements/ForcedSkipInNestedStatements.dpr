program ForcedSkipInNestedStatements;

{ The skip after a System routine's argument beyond its last in a statement, in begins, a case or a try, read on as
  dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: An Extra Argument in Brackets, a Variant Part's Field Type Before a
  Parenthesis, and E2005 or E2124, as dcc64", its probes): the tokens from the comma skipped up to end, the innermost
  begin's, case's or try's end missing, the one around it taking the end the skip stopped at as its own, the statements
  after it read (E2010), so that each routine here ends at one end fewer than it opens, the routine's block taking it
  where it is the one around; at a word that starts a statement the one around reads on from it, E2066 there. Written
  for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I: Integer; S: string; B: Boolean;

procedure TwoBegins;
begin
  begin
    I := Length(S, 1);
    I := 'a';
  end;

procedure ThreeBegins;
begin
  begin
    begin
      I := Length(S, 1);
      I := 'a';
    end;
    I := 'b';
  end;

procedure FourBegins;
begin
  begin
    begin
      begin
        I := Length(S, 1);
        I := 'a';
      end;
      I := 'b';
    end;
    I := 'c';
  end;

procedure CaseInBegin;
begin
  begin
    case I of
      1: I := Length(S, 1);
    end;
    I := 'b';
  end;

procedure TryInBegin;
begin
  begin
    try
      I := Length(S, 1);
    finally
      I := 'a';
    end;
    I := 'b';
  end;

procedure WordInBegins;
begin
  begin
    begin
      I := Length(S, 1);
      I := 'a';
      if B then I := 'b';
      I := 'c';
    end;
    I := 'd';
  end;

procedure After;
begin
  I := 'e';
end;

begin
  TwoBegins; ThreeBegins; FourBegins; CaseInBegin; TryInBegin; WordInBegins; After;
  I := 'z';
end.
