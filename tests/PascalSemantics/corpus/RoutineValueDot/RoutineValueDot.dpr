program RoutineValueDot;

{ A procedure where a constant's value is wanted after its missing =, read as an anonymous method whose block the
  program's end. ends, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: An Inline Declaration Where a Constant's
  Value Is Wanted After Its Missing =, as dcc64", its probes): the routine declared in it the anonymous method's
  declaration, the main block's begin E2066 after its block, then E2671 at the dot, "';' expected" at the end of file.
  Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

const
  N
  procedure;

  procedure Q;
  begin
    Lost1 := 1;
  end;

  begin
    Lost2 := 1;
  end

begin
  Lost3 := 1;
end.
