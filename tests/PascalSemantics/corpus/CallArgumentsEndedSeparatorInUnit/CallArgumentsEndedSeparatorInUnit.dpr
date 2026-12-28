program CallArgumentsEndedSeparatorInUnit;

{$APPTYPE CONSOLE}

// Calls ended early in a used unit, as dcc64 37.0 reads them there as in a program: SetLength(S; E2035 and
// "')' expected" at the next statement's :=, a header's call "')' expected"; then F2063.

uses
  CallArgumentsEndedSeparatorU;

begin
end.
