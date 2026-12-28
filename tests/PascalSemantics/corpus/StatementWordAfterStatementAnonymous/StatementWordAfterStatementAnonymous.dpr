program StatementWordAfterStatementAnonymous;

{ A try right after a statement whose semicolon is missing in an anonymous method's block, as dcc64 37.0 reads it
  (TO-DO-PAS "Native Pascal: Statement Words After a Statement Missing Its Semicolon, as dcc64", its probes): "'END'
  expected" at the word for the method's block and again for the routine's, then the routine's semicolon "';'
  expected", "'.' expected" after the end the skip from the word stops at, and W1011 after the next end. Written for
  these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TProc = reference to procedure;

var
  I: Integer;
  P: TProc;

procedure Outer;
begin
  P := procedure
    begin
      I := 1
      try I := 2; finally end;
      I := 'b';
    end;
  I := 'c';
end;

procedure Later;
begin
  I := 'd';
end;

begin
  I := 'e';
end.
