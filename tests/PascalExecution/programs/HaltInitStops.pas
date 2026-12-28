unit HaltInitStops;

{ HaltInInitialization's second unit, whose initialization section halts (TO-DO-PAS "Native Pascal: Halt During
  Initialization Finalizes the Units Initialized"): its initialization started, so it is finalized too. }

interface

uses
  HaltInitFirst;

var
  GB: TTracked;

implementation

initialization
  GB.Tag := 2;
  WriteLn('stops initialization');
  Halt(3);
  WriteLn('not reached');

finalization
  WriteLn('stops finalization');

end.
