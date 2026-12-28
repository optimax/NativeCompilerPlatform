program F2063BeforeInterfaceErrors;

{ A unit whose interface uses a unit with errors in its implementation and has errors of its own after its uses clause,
  as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: F2063 After a Used Unit's Errors"): dcc64 compiles the used unit
  whole there, so its errors and its F2063, and none of the first unit's. }

{$APPTYPE CONSOLE}

uses
  F2063BeforeInterfaceErrorsA;

var
  I: Integer;

begin
  I := Missing;
end.
