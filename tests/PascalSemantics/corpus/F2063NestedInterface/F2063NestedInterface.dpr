program F2063NestedInterface;

{ A unit with errors used through the interfaces of two others, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal:
  F2063 After a Used Unit's Errors"): its errors, then F2063 at its name in the uses clause that names it, the second
  unit's, and nothing more, of the units that use it or of the program. }

{$APPTYPE CONSOLE}

uses
  F2063NestedInterfaceA;

var
  I: Integer;

begin
  I := Missing;
end.
