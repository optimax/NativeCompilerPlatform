program FinalizationCalls;
{ A unit's finalization named as a procedure, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: A Unit's Finalization and
  Initialization Called as Procedures"): U.finalization runs the unit's finalization section and finalizes its globals,
  once, so that it does nothing named again, nor at the program's end, where the unit's class destructors still run; a
  procedural variable takes it, its address is no nil, and SizeOf of it is 0, as of any procedure's name. A unit that
  finalizes nothing has one that does nothing; &finalization is the last unit's of the uses clause; in its own finalization
  section a unit's does nothing; U.U is the unit again (U.U.X). U.U where a type should be, and a unit's name where no dot
  follows it, are tests\PascalSemantics' corpus FinalizationNames. }
{$APPTYPE CONSOLE}

uses
  FinalizationCallsA, FinalizationCallsB, FinalizationCallsC, FinalizationCallsLast;

type
  TProc = procedure;

var
  P: TProc;

procedure Nothing;
begin
end;

begin
  WriteLn('main ', Count, ' [', Text, ']');
  BText := 'x';
  BText := BText + 'y';
  P := FinalizationCallsA.finalization;
  WriteLn(Assigned(P), ' ', SizeOf(FinalizationCallsA.finalization), ' ', SizeOf(Nothing));
  FinalizationCallsA.finalization;
  WriteLn('after the call ', Count, ' [', Text, ']');
  P;
  FinalizationCallsA.Finalization();
  WriteLn('after P ', Count);
  FinalizationCallsB.finalization;
  WriteLn('B [', BText, ']');
  P := FinalizationCallsC.finalization;
  P;
  FinalizationCallsC.finalization;
  WriteLn('C ', @FinalizationCallsC.finalization <> nil, ' ', Addr(FinalizationCallsC.finalization) <> nil);
  &finalization;
  WriteLn('after &finalization');
  P := System.finalization;
  WriteLn(Assigned(P));
  FinalizationCallsA.FinalizationCallsA.Count := 20;
  WriteLn(FinalizationCallsA.FinalizationCallsA.Count);
end.

(* Output:
A class constructor
main 10 [abcdef]
TRUE 0 0
A finalization 11 [abcdef]
A finalization named again
after the call 11 []
after P 11
B []
C TRUE TRUE
Last finalization
after &finalization
TRUE
20
A class destructor
*)
