program TryEndedEarly;
{ A try statement whose statements end at a token after a statement that ends none, as dcc64 37.0 reads it (TO-DO-PAS
  "Native Pascal: A Unit's Initialization and a try Statement Ended at a Token That Ends None, as dcc64", its probes):
  E2125 at the token, the tokens skipped past except and finally up to end, which the block around the try takes as
  its own, or up to if, E2066 there, the if read as the block's next statement; where the block has an end of its own,
  "Declaration expected" and "'.' expected" after it, the routine and the block after them bound. Written for these
  checks; the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

var
  I: Integer;

procedure Parenthesis;
begin
  try
    I := 1;
    I := 2 )
    I := 'a';
  except
    I := 'b';
  end;

procedure AtIf;
begin
  try
    I := 1;
    I := 2 ,
    if I = 1 then
      I := 'c';
  end;

procedure Bracket;
begin
  try
    I := 1;
    I := 2 ]
    I := 'd';
  finally
    I := 'e';
  end;
  I := 'f';
end;

procedure After;
begin
  I := 'g';
end;

begin
  I := 'h';
end.
