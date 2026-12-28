program ClassVarsHalt;
{ Halt in a class constructor, as dcc64 37.0 runs it (TO-DO-PAS "Native Pascal: A Managed Record's Class Variable Finalized,
  as dcc64"; Lowerer.ClassConstructors.cs' UnitParts): the unit's classes begun are ended in the reverse order, the halting
  one's class destructor and class variables included, those of the class not begun not, with ExitCode Halt's code. Init
  and Fin are the operators, with the record's serial number. Written for these checks; dcc64 37.0's output at -O0 and
  -O2. }
{$APPTYPE CONSOLE}
uses
  ClassVarsHaltUnit;

begin
  WriteLn('not reached ', TFirst.A.N, ' ', THalting.B.N, ' ', TNotBegun.C.N);
end.

(* Libraries: ClassVarsHaltUnit *)
(* Output:
Init 1
Init 2
THalting.Make 2
THalting.Unmake 2
Fin 2
Fin 1
*)
(* ExitCode: 3 *)
