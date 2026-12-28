program F2063Initialization;

{ A used unit with a warning in a routine and an error in its initialization alone, as dcc64 37.0 reports them
  (TO-DO-PAS "Native Pascal: F2063 After a Used Unit's Errors"): the warning, the error, then F2063; a unit with
  warnings alone gives none. }

{$APPTYPE CONSOLE}

uses
  F2063InitializationWarned, F2063InitializationUnit;

var
  I: Integer;

begin
  I := Missing;
end.
