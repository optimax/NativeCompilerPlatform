unit UnitStepsFirst;
{ The first unit of UnitStepsHalt.dpr, UnitStepsExit.dpr, UnitStepsClassHalt.dpr, UnitStepsRaise.dpr and
  UnitStepsRaiseInInit.dpr ("Across" slice 3, Documents/architecture/pascal-csharp-across-draft.md, section 5.7): started
  first and finalized last, it shows ExitCode as the units finalized before it leave it. }

interface

implementation

initialization
  WriteLn('first initialization');

finalization
  WriteLn('first finalization, ExitCode ', ExitCode);
end.
