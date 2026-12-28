program FinalizationEndedEarly;
{ A used unit's finalization whose statements end at a closing parenthesis, as dcc64 37.0 reads it (TO-DO-PAS "Native
  Pascal: A Unit's Initialization and a try Statement Ended at a Token That Ends None, as dcc64", its probes): no hint,
  "'END' expected" at the parenthesis, the tokens skipped up to if, "'.' expected" there, nothing read after it.
  Written for these checks; the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

uses
  FinalEndedUnit;

begin
end.
