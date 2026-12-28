program ProceduralInitializersOrder;

{ A unit's procedural global and typed constant initialized with a routine hold it before any unit's initialization,
  as dcc64 37.0's static data does (TO-DO-PAS "Native Pascal: A Procedural Global or Typed Constant Initialized With a
  Routine"): ProceduralInitializersEarly, initialized first since ProceduralInitializersLate's interface uses it, calls
  them in its initialization section, before ProceduralInitializersLate's runs. The output at the end is dcc64 37.0's. }

{$APPTYPE CONSOLE}

uses
  ProceduralInitializersLate;

begin
  WriteLn('program: ', LateFn(10), ' ', LateTable[0](11));
end.

(* Output:
Early initialization: TRUE 21 TRUE 6
Late initialization: 15 FALSE
program: 30 33
*)
