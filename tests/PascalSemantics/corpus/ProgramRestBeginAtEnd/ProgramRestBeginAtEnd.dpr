program ProgramRestBeginAtEnd;
{ A program's end; then begin and a statement, the file's last, as dcc64 37.0 reads them: "'.' expected" at the
  semicolon, the statement bound, "Statement expected" a line after the file's last (TO-DO-PAS "Native Pascal: W1011
  After a Unit's Final Dot Written as a Semicolon, as dcc64"). Written for these checks; the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

begin
end;
begin
  X := 1;
