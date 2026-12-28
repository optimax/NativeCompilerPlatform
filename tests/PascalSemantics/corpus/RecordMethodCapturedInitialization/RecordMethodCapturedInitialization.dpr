program RecordMethodCapturedInitialization;
{ A unit whose initialization and finalization each hold an anonymous method that names a record's method on its own var
  or out parameter given to a reference to procedure (TO-DO-PAS "Native Pascal: E2555 for an Anonymous Method's Own
  Parameter in a Program's Block or a Unit's Initialization, as dcc64", its probes): dcc64 37.0 reports E2555 for the
  first parameter alone at finalization, then F2063 here. Written for these checks; dcc64 37.0's lines. }
{$APPTYPE CONSOLE}

uses
  CapturedInitialization;

begin
end.
