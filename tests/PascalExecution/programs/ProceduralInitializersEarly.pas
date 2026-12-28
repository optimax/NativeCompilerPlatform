unit ProceduralInitializersEarly;

{ ProceduralInitializersOrder's unit initialized first, since ProceduralInitializersLate's interface uses it: its
  initialization section calls that unit's procedural global and typed constant, which hold their routine before any
  unit's initialization (TO-DO-PAS "Native Pascal: A Procedural Global or Typed Constant Initialized With a Routine"). }

interface

var
  EarlySaw: Integer;

implementation

uses
  ProceduralInitializersLate;

initialization
  EarlySaw := LateFn(7);
  WriteLn('Early initialization: ', Assigned(LateFn), ' ', EarlySaw, ' ', Assigned(LateTable[0]), ' ', LateTable[0](2));
end.
