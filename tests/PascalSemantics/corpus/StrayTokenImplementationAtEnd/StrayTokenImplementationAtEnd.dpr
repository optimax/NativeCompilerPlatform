program StrayTokenImplementationAtEnd;
{ A used unit's token among its implementation's declarations that starts none, then a name, the file's last, as dcc64
  37.0 reads them: "Declaration expected" at the token, the name skipped, the unit's end missing without an error, "'.'
  expected" at the end of file; then F2063 (TO-DO-PAS "Native Pascal: A Stray Token at a File's End Read as dcc64").
  Written for these checks; the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

uses
  StrayImplementationUnit;

begin
end.
