program F2063UnitCompiledWhole;

{ Two used units with errors, the first in its implementation, the second in its interface, as dcc64 37.0 reports them
  (TO-DO-PAS "Native Pascal: F2063 After a Used Unit's Errors"): dcc64 compiles the first whole before it reads the
  second, so the first's errors and its F2063 alone. }

{$APPTYPE CONSOLE}

uses
  F2063UnitCompiledWholeA, F2063UnitCompiledWholeB;

var
  I: Integer;

begin
  I := Missing;
end.
