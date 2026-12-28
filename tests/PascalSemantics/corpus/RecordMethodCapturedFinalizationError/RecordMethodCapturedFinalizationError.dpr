program RecordMethodCapturedFinalizationError;
{ A unit whose initialization holds an anonymous method that names a record's method on its own var parameter given to
  a reference to procedure, an error in its finalization after it (TO-DO-PAS "Native Pascal: E2555 for an Anonymous
  Method's Own Parameter in a Program's Block or a Unit's Initialization, as dcc64", its probes): dcc64 37.0 reports no
  E2555 at finalization after an error in the sections, the E2010 alone, then F2063 here. Written for these checks;
  dcc64 37.0's lines. }
{$APPTYPE CONSOLE}

uses
  CapturedFinalizationError;

begin
end.
