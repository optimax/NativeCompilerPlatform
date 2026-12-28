program Options;
{ The program of npas's command-line checks (tests\PascalExecution\Program.cs, TO-DO-PAS "npas: The Command Line"): its
  unit is in units (-U), its include file in include (-I), and what it writes first depends on LOUD (-D). }
uses
  Far;
begin
  {$IFDEF LOUD}
  WriteLn('LOUD');
  {$ELSE}
  WriteLn('quiet');
  {$ENDIF}
  WriteLn(FarAway);
  {$I Greeting.inc}
end.
