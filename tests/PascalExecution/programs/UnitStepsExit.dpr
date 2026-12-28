program UnitStepsExit;
{ Exit in a unit's initialization and finalization sections ("Across" slice 3, Documents/architecture/
  pascal-csharp-across-draft.md, section 5.7), as dcc64 37.0 runs it: it ends the section alone, the program going on
  with the next unit's initialization, its main block and the next unit's finalization; Exit in the finalization section
  skips the unit's globals' finalization too, which dcc64 runs at the section's end. }

{$APPTYPE CONSOLE}

uses
  UnitStepsFirst, UnitStepsExiting;

begin
  WriteLn('main, G.Tag ', G.Tag);
  G.Tag := 2;
end.

(* Libraries: UnitStepsFirst UnitStepsExiting *)
(* Output:
first initialization
exiting G initialized
exiting initialization
main, G.Tag 1
exiting finalization
first finalization, ExitCode 0
*)
