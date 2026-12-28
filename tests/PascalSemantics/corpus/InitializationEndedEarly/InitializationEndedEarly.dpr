program InitializationEndedEarly;
{ A used unit's initialization whose statements end at a token after a statement that ends none (a closing
  parenthesis), as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: A Unit's Initialization and a try Statement Ended
  at a Token That Ends None, as dcc64", its probes): the initialization's hints first (H2077 of both values, H2164 of
  the global nothing names), then "'END' expected" at the token, the tokens skipped up to procedure, "'.' expected"
  there, the routine after it bound. Written for these checks; the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

uses
  InitEndedUnit;

begin
end.
