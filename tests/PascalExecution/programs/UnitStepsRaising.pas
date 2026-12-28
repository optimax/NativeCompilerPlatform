unit UnitStepsRaising;
{ UnitStepsRaiseInInit.dpr's second unit ("Across" slice 3, Documents/architecture/pascal-csharp-across-draft.md,
  section 5.7): its initialization section raises an exception that nothing handles. }

interface

uses
  SysUtils, UnitStepsFirst;

implementation

initialization
  WriteLn('raising initialization');
  raise Exception.Create('initialization failed');

finalization
  WriteLn('raising finalization, ExitCode ', ExitCode);
end.
