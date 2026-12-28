program UnitStepsClassHalt;
{ Halt in a class constructor ("Across" slice 3, Documents/architecture/pascal-csharp-across-draft.md, section 5.7), as
  dcc64 37.0 runs it: the unit's classes are finalized, their class destructors run, but its globals were never
  initialized and its initialization section never ran, so neither its finalization section nor its globals'
  finalization runs; the units before it are finalized, with ExitCode Halt's code. }

{$APPTYPE CONSOLE}

uses
  UnitStepsFirst, UnitStepsClassHalting;

begin
  WriteLn('not reached, ', G.Tag);
end.

(* Libraries: UnitStepsFirst UnitStepsClassHalting *)
(* Output:
first initialization
class constructor halts with 9
class destructor
first finalization, ExitCode 9
*)
(* ExitCode: 9 *)
