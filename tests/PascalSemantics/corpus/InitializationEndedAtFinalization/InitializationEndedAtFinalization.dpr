program InitializationEndedAtFinalization;
{ A used unit's initialization whose statements end at do after a call, as dcc64 37.0 reads it (TO-DO-PAS "Native
  Pascal: A Unit's Initialization and a try Statement Ended at a Token That Ends None, as dcc64", its probes): H2077
  of I, though the finalization names it, then "'END' expected" at do, the tokens skipped up to finalization,
  "'.' expected" there, the finalization's statements bound. Written for these checks; the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

uses
  InitAtFinalizationUnit;

begin
end.
