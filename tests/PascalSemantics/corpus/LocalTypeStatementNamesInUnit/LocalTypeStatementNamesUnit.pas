unit LocalTypeStatementNamesUnit;

{ The unit of LocalTypeStatementNames: a routine's local type named in E2014 after the unit's name and the routine's,
  as dcc64 37.0 names it compiling the unit; its own types, in the program, without it. }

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
  UL;
  UU;
end;

procedure UOver(A: Integer);
type
  TUO = record X: Integer; end;
var
  UO: TUO;
begin
  UO;
end;

end.
