program TryClausesEndedEarly;
{ A try statement whose except's or finally's statements, or its own before an else, end at a token after a statement
  that ends none, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: A Unit's Initialization and a try Statement Ended
  at a Token That Ends None, as dcc64", its probes): "'END' expected" there after except or finally, E2125 at the else,
  the tokens skipped up to end, which the block around the try takes as its own; where the block has an end of its
  own, "Declaration expected" and "'.' expected" after it. Written for these checks; the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

var
  I: Integer;
  C: Boolean;

procedure InFinally;
begin
  try
    I := 1;
  finally
    I := 2;
    I := 3 then
    I := 'a';
  end;

procedure InExcept;
begin
  try
    I := 1;
  except
    I := 2
    else
    I := 'b';
  end;

procedure BeforeElse;
begin
  try
    if C then
      I := 1
    else
      I := 2
    else
    I := 'c';
  finally
    I := 'd';
  end;
  I := 'e';
end;

begin
  I := 'f';
end.
