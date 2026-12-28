program UnitRestAsmEnd;
{ A used unit's routine with an asm statement, whose block's end dcc64 37.0 for Win64 takes for the unit's, as it
  reads them: E1025, the routine's "';' expected" at asm, "'.' expected" after that end, the next end read as the
  unit's, W1011 at its semicolon; then F2063 (TO-DO-PAS "Native Pascal: W1011 After a Unit's Final Dot Written as a
  Semicolon, as dcc64"). Written for these checks; the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

uses
  RestAsmEndUnit;

begin
end.
