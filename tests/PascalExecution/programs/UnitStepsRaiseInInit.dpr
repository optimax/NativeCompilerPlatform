program UnitStepsRaiseInInit;
{ An exception that escapes a unit's initialization section ("Across" slice 3, Documents/architecture/
  pascal-csharp-across-draft.md, section 5.7): the units whose initialization began, the one that raised included, are
  finalized in the reverse order, the later ones and the program not, as dcc64 37.0 finalizes them. Native Pascal writes
  the exception's message first, as it does for one that escapes the main block, with ExitCode 1; dcc64 finalizes the
  units with ExitCode 0, then writes "Runtime error 217 at" an address, and its process then ends in an access violation. }

{$APPTYPE CONSOLE}

uses
  SysUtils, UnitStepsFirst, UnitStepsRaising, UnitStepsLater;

begin
  WriteLn('not reached');
end.

(* Libraries: UnitStepsFirst UnitStepsRaising UnitStepsLater *)
(* Output:
first initialization
raising initialization
raising finalization, ExitCode 1
first finalization, ExitCode 1
*)
(* ExitCode: 1 *)
