program LocalTypeStatementNamesInUnit;

{ LocalTypeStatementNames' unit with its errors (TO-DO-PAS "Native Pascal: F2063 After a Used Unit's Errors"): a
  routine's local type named in E2014 after the unit's name and the routine's, as dcc64 37.0 names it compiling the
  unit, then F2063 at the unit's name, as dcc64 stops there; LocalTypeStatementNames uses the unit without them. }

{$APPTYPE CONSOLE}

uses
  LocalTypeStatementNamesUnit;

begin
end.
