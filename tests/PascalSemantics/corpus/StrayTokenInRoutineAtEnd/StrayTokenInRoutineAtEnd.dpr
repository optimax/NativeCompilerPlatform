program StrayTokenInRoutineAtEnd;
{ A token among a routine's declarations that starts none, then a name, the file's last, as dcc64 37.0 reads them:
  "Declaration expected" at the token, the name skipped, the routine's block missing without an error, "';' expected"
  at the end of file, nothing after it (TO-DO-PAS "Native Pascal: A Stray Token at a File's End Read as dcc64").
  Written for these checks; the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

procedure P;
var
  X: Integer;
;
Y
