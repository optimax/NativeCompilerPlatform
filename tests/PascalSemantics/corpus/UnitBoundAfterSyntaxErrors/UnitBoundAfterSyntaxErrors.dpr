program UnitBoundAfterSyntaxErrors;

{$APPTYPE CONSOLE}

// A used unit with syntax errors bound all the same, as dcc64 37.0 binds it (TO-DO-PAS "Native Pascal: A Property
// Accessor's Dot in a Used Unit and After a class var Accessor, as dcc64", its probes): its binding's errors among its
// syntax errors, on to its end, then F2063 at its name. dcc64's lines. Written for these checks.

uses
  UnitBoundAfterSyntaxErrorsUnit;

begin
  P;
end.
