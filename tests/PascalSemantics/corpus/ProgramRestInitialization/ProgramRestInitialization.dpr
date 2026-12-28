program ProgramRestInitialization;
{ A program's end; then initialization, as dcc64 37.0 reads them: "'.' expected" at the semicolon, "'BEGIN' expected"
  at initialization, its statement bound (TO-DO-PAS "Native Pascal: W1011 After a Unit's Final Dot Written as a
  Semicolon, as dcc64"). Written for these checks; the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

begin
end;

initialization
  Z := 2;
end.
