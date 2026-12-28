program F2063UnitErrors;

{ A used unit with errors of its binding alone, in its interface and its implementation, as dcc64 37.0 reports them
  (TO-DO-PAS "Native Pascal: F2063 After a Used Unit's Errors"): the unit's errors, then F2063 at its name, its file's
  name, which ends the compilation, so that nothing of the program after it is reported, its syntax error neither. }

{$APPTYPE CONSOLE}

uses
  F2063UnitErrorsUnit;

var
  I: Integer;

begin
  I := (1 + ;
  I := Missing;
end.
