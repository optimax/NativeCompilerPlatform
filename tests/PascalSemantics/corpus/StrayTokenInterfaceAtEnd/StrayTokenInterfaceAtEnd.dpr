program StrayTokenInterfaceAtEnd;
{ A used unit's token among its interface's declarations that starts none, the file's last, as dcc64 37.0 reads it:
  "Declaration expected" at it, "'IMPLEMENTATION' expected" at the end of file, "Declaration expected" a line further
  down; then F2063 (TO-DO-PAS "Native Pascal: A Stray Token at a File's End Read as dcc64"). Written for these checks;
  the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

uses
  StrayInterfaceUnit;

begin
end.
