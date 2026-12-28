program StatementWordAfterStatementMainBlock;

{ A try right after a statement whose semicolon is missing in the program's main block, as dcc64 37.0 reads it
  (TO-DO-PAS "Native Pascal: Statement Words After a Statement Missing Its Semicolon, as dcc64", its probes): "'END'
  expected" at the word, then W1011 after the try's end. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I: Integer;

procedure Before;
begin
  I := 'a';
end;

begin
  I := 1
  try I := 2; finally end;
  I := 'b';
end.
