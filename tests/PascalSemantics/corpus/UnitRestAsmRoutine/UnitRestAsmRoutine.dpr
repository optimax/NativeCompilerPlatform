program UnitRestAsmRoutine;
{ A used unit's end; then a routine with an asm statement, as dcc64 37.0 for Win64 reads them: "'.' expected" at the
  semicolon, E1025 and the routine's "';' expected" at asm, the asm block's end the unit's, W1011 at its semicolon;
  then F2063 (TO-DO-PAS "Native Pascal: W1011 After a Unit's Final Dot Written as a Semicolon, as dcc64"). Written for
  these checks; the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

uses
  RestAsmRoutineUnit;

begin
end.
