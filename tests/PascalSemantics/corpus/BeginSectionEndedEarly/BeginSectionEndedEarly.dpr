program BeginSectionEndedEarly;
{ A used unit's begin section whose statements end at a closing bracket, as dcc64 37.0 reads it (TO-DO-PAS "Native
  Pascal: A Unit's Initialization and a try Statement Ended at a Token That Ends None, as dcc64", its probes): H2077 of
  both values, "'END' expected" at the bracket, the tokens skipped up to begin, "'.' expected" there, then a begin
  section read from it, its statement bound, and W1011 after its end. Written for these checks; the lines are dcc64
  37.0's. }
{$APPTYPE CONSOLE}

uses
  BeginEndedUnit;

begin
end.
