program RoutineOfRoutineName;

{$APPTYPE CONSOLE}

// A routine's implementation named after a routine or a unit (procedure P.M, procedure SysUtils.M), as dcc64 37.0
// reports it: E2004 or E2003 for the name, then "';' expected but '.' found".

uses
  System.SysUtils;

procedure P; begin end;
procedure P.M; begin end;
procedure SysUtils.M; begin end;
procedure Q; forward;
procedure Q.M(X: Integer); begin end;
procedure Q; begin end;

const
  C = 1;

procedure C.M; begin WriteLn(X); end;
procedure C.N; begin end;

var
  Z: Integer;
begin
  Z := Gone;
end.
