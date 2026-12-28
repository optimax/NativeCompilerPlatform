unit LocalTypeStatementNamesUnit;

{ The unit of LocalTypeStatementNames: its own types, in the program, named without its name. Without errors, so that
  dcc64 37.0 compiles the program after it (TO-DO-PAS "Native Pascal: F2063 After a Used Unit's Errors"):
  LocalTypeStatementNamesInUnit gives its routines' local types named in E2014 after the unit's name and the routine's. }

interface

type
  TUG = record X: Integer; end;

var
  UG: TUG;
  UE: (uea, ueb);

procedure UProc;
procedure UOver(A: Integer); overload;

implementation

procedure UProc;
type
  TUL = record X: Integer; end;
var
  UL: TUL;
  UU: (uua, uub);
begin
  UL.X := 1;
  UU := uub;
  WriteLn(UL.X, Ord(UU));
end;

procedure UOver(A: Integer);
type
  TUO = record X: Integer; end;
var
  UO: TUO;
begin
  UO.X := A;
  WriteLn(UO.X);
end;

end.
