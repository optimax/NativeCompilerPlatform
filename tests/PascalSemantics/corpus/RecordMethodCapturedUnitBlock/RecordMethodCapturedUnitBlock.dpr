program RecordMethodCapturedUnitBlock;
{ A unit whose block is begin and end, holding an anonymous method that names a record's method on its own untyped
  parameter, cast, given to a reference to procedure (TO-DO-PAS "Native Pascal: E2555 for an Anonymous Method's Own
  Parameter in a Program's Block or a Unit's Initialization, as dcc64", its probes): dcc64 37.0 reports E2555 for the
  parameter at the unit's end, then F2063 here. Written for these checks; dcc64 37.0's lines. }
{$APPTYPE CONSOLE}

uses
  CapturedUnitBlock;

begin
end.
