program StrayTokenBeforeBlock;
{ A token among a program's declarations that starts none, then the block without its dot, the file's last, as dcc64
  37.0 reads them: "Declaration expected" at the token, the recovery over at begin, the block's errors reported, "'.'
  expected" at the end of file (TO-DO-PAS "Native Pascal: A Stray Token at a File's End Read as dcc64"). Written for
  these checks; the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

var
  X: Integer;
;
begin
  X := ;
  X := 'a';
end
