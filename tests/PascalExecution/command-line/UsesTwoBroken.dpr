program UsesTwoBroken;
{ npas --past-unit-errors (tests\PascalExecution\Program.cs, TO-DO-PAS "Native Pascal: A Switch to Compile On Past a Used Unit's
  Errors"): without it Broken's E2003 and its F2063, where npas stops as dcc64 37.0 does; with it AlsoBroken's E2003 and F2063
  after them too, then the program's own E2003. }
uses
  Broken, AlsoBroken;
begin
  WriteLn(Twice(21) + Thrice(1) + Missing3);
end.
