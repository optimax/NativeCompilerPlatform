program UnitStepsHalt;
{ Halt in a unit's finalization section ("Across" slice 3, Documents/architecture/pascal-csharp-across-draft.md, section
  5.7), as dcc64 37.0 runs it: the rest of the unit's finalization section and its globals' finalization do not run, but
  its class destructors still do, and so do the units finalized after it, with ExitCode Halt's code, which the program
  ends with. }

{$APPTYPE CONSOLE}

uses
  UnitStepsFirst, UnitStepsHalting;

begin
  WriteLn('main, G.Tag ', G.Tag);
end.

(* Libraries: UnitStepsFirst UnitStepsHalting *)
(* Output:
first initialization
halting class constructor
halting G initialized
halting initialization
main, G.Tag 1
halting finalization, ExitCode 0
halting class destructor
first finalization, ExitCode 7
*)
(* ExitCode: 7 *)
