program UnitStepsRaise;
{ An exception the main block does not handle ("Across" slice 3, Documents/architecture/pascal-csharp-across-draft.md,
  section 5.7), as dcc64 37.0 runs it: its message written (Native Pascal's, without the module and the address), ExitCode
  1, then the units finalized, as Halt(ExitCode) finalizes them, so that a finalization section that sets ExitCode sets
  the program's exit code. }

{$APPTYPE CONSOLE}

uses
  SysUtils, UnitStepsFirst, UnitStepsCode;

begin
  WriteLn('main');
  raise Exception.Create('main failed');
end.

(* Libraries: UnitStepsFirst UnitStepsCode *)
(* Output:
first initialization
code initialization
main
code finalization, ExitCode 1
first finalization, ExitCode 5
*)
(* ExitCode: 5 *)
