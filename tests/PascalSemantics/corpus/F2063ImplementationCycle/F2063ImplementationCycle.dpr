program F2063ImplementationCycle;

{ Two units whose implementations use each other, both with errors there, as dcc64 37.0 reports them (TO-DO-PAS "Native
  Pascal: F2063 After a Used Unit's Errors"): dcc64 compiles the second whole where the first's implementation names it,
  the first's interface known, so the second's errors and its F2063 there, and none of the first's. }

{$APPTYPE CONSOLE}

uses
  F2063ImplementationCycleA;

var
  I: Integer;

begin
  I := Missing;
end.
