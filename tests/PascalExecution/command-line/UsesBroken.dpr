program UsesBroken;
{ npas's diagnostic in a unit found on the unit path (-U) by its line and column, as in the program's own source
  (tests\PascalExecution\Program.cs, TO-DO-PAS "npas: Lines and Columns of Diagnostics in Units"): Broken's E2003. }
uses
  Broken;
begin
  WriteLn(Twice(21));
end.
