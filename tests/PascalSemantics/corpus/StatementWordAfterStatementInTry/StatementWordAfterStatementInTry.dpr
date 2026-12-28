program StatementWordAfterStatementInTry;

{ A try right after a statement whose semicolon is missing among a try statement's statements, as dcc64 37.0 reads it
  (TO-DO-PAS "Native Pascal: Statement Words After a Statement Missing Its Semicolon, as dcc64", its probes): E2125
  "EXCEPT or FINALLY expected" at the word, then the routine's semicolon "';' expected" there, "'.' expected" after the
  end the skip from the word stops at, and W1011 after the next end. Written for these checks; the lines are dcc64
  37.0's. }

{$APPTYPE CONSOLE}

var
  I: Integer;

procedure TryInTry;
begin
  try
    I := 1
    try I := 2; finally end;
    I := 'b';
  finally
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
