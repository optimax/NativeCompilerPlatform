program F2063NestedImplementation;

{ A unit with errors used through the implementations of two others, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal:
  F2063 After a Used Unit's Errors"): its errors, then F2063 at its name in the second unit's implementation, and
  nothing more. }

{$APPTYPE CONSOLE}

uses
  F2063NestedImplementationA;

var
  I: Integer;

begin
  I := Missing;
end.
