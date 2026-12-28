program F2063InterfaceCycle;

{ A unit whose interface uses a unit whose implementation uses it, both with errors in their implementations, as dcc64
  37.0 reports them (TO-DO-PAS "Native Pascal: F2063 After a Used Unit's Errors"): the second's implementation waits for
  the first's interface, and dcc64 compiles the first's implementation before it, so the first's errors and its F2063
  alone. }

{$APPTYPE CONSOLE}

uses
  F2063InterfaceCycleA;

var
  I: Integer;

begin
  I := Missing;
end.
