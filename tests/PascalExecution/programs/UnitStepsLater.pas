unit UnitStepsLater;
{ UnitStepsRaiseInInit.dpr's third unit ("Across" slice 3, Documents/architecture/pascal-csharp-across-draft.md, section
  5.7): started after a unit whose initialization raised, so never started, nor finalized. }

interface

uses
  UnitStepsRaising;

implementation

initialization
  WriteLn('not reached');

finalization
  WriteLn('not reached either');
end.
