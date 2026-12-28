program CutNameFarAlongInUnit;

{$APPTYPE CONSOLE}

// A cut in a call's arguments whose name after the dot blanks put more than 10 columns from the error before it, in a used
// unit, as dcc64 37.0 reads it there as in the main source: "'END' expected" at a closing parenthesis or a comma after it,
// the call checked at the name (E2035); after a semicolon the statements bound; E2066 at a name after it; then F2063.

uses
  CutNameFarAlongU;

begin
end.
