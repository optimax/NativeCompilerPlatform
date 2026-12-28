program FlowGlobalsRoutinesNameUnit;
{ A used unit's globals that a routine or its finalization names, given a value twice in its initialization before
  they are read: no H2077, as dcc64 37.0 hints none of them (TO-DO-PAS "Native Pascal: H2077 for a Global Variable a
  Routine Names, as dcc64", its probes); one nothing else names H2077. Written for these checks; the lines are dcc64
  37.0's. }
{$APPTYPE CONSOLE}

uses
  FlowNamedUnit;

begin
end.
