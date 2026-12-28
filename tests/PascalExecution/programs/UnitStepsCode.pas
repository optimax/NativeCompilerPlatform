unit UnitStepsCode;
{ UnitStepsRaise.dpr's second unit ("Across" slice 3, Documents/architecture/pascal-csharp-across-draft.md, section 5.7):
  its finalization section sets ExitCode, after an exception the program did not handle. }

interface

uses
  UnitStepsFirst;

implementation

initialization
  WriteLn('code initialization');

finalization
  WriteLn('code finalization, ExitCode ', ExitCode);
  ExitCode := 5;
end.
