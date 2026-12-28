program RoutineOfValueName;

{$APPTYPE CONSOLE}

// A routine's implementation named after an enumeration's value, a constant or a variable (procedure C.M), as
// dcc64 37.0 reports it: E2004 for the name, then "';' expected but '.' found".

type
  TE = (EA, EB);

const
  C = 1;

var
  V: Integer;

procedure C.M; begin end;
procedure V.M(X: Integer); begin end;
procedure EA.M; begin end;
function EA.N: Integer; begin end;

var
  Z: Integer;
begin
  Z := Gone;
end.
