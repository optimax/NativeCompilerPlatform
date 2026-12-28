program CallArgumentsEndedInUnit;

{$APPTYPE CONSOLE}

// A call whose arguments end at a semicolon in a used unit, as dcc64 37.0 reads it there as in the main source: the call
// checked there (E2035, E2010), else "')' expected", for WriteLn "',' or ')' expected"; then F2063.

uses
  CallArgumentsEndedU;

begin
end.
