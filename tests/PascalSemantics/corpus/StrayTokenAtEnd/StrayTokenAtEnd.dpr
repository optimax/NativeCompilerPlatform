program StrayTokenAtEnd;
{ A token among a program's declarations that starts none, then a name, the file's last, as dcc64 37.0 reads them:
  "Declaration expected" at the token, the name skipped, the block missing without an error, "'.' expected" at the end
  of file (TO-DO-PAS "Native Pascal: A Stray Token at a File's End Read as dcc64"). Written for these checks; the lines
  are dcc64 37.0's. }
{$APPTYPE CONSOLE}

var
  X: Integer;
)
Y
