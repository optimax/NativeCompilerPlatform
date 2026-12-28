program StatementWordAfterStatementInUnit;

{ A try right after a statement whose semicolon is missing in a unit's routine, as dcc64 37.0 reads it (TO-DO-PAS
  "Native Pascal: Statement Words After a Statement Missing Its Semicolon, as dcc64", its probes): "'END' expected" at
  the word, the routine's semicolon "';' expected" there, the unit's implementation ending at the word, the tokens
  skipped up to an end, the unit's, "'.' expected" after it, and W1011 after the next end. Written for these checks; the
  lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

uses StatementWordUnit;

begin
  Run;
end.
