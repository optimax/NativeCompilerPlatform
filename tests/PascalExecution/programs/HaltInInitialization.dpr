program HaltInInitialization;

{ Halt in a unit's initialization section (TO-DO-PAS "Native Pascal: Halt During Initialization Finalizes the Units
  Initialized"), as dcc64 37.0 runs it: the units whose initialization started, the one that halts included, are
  finalized in the reverse order (each one's finalization section, its globals, its class destructors); the later
  units and the program are not, their globals never initialized; the exit code is Halt's. }

{$APPTYPE CONSOLE}

uses
  HaltInitFirst, HaltInitStops, HaltInitLater;

var
  GP: TTracked;

begin
  GP.Tag := 5;
  WriteLn('not reached');
end.

(* Libraries: HaltInitFirst HaltInitStops HaltInitLater *)

(* Output:
first class constructor
init
first initialization
init
stops initialization
stops finalization
fin 2
first finalization
fin 1
first class destructor
*)
(* ExitCode: 3 *)
