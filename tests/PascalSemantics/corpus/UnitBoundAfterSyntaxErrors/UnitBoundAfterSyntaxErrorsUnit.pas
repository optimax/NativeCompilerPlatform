unit UnitBoundAfterSyntaxErrorsUnit;

interface

procedure P;

implementation

procedure P;
begin
  X := ;
  Y := 1;
end;

procedure Q;
begin
  Z := 2;
end;

finalization
  W := 3;
end.
