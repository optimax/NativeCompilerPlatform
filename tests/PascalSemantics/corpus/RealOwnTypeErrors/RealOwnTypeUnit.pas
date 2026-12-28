unit RealOwnTypeUnit;

interface

procedure UnitReal(X: Real); overload;
procedure UnitReal(X: Double); overload;
procedure UnitVarReal(var X: Real);
procedure UnitVarDouble(var X: Double);

implementation

procedure UnitReal(X: Real);
begin
  WriteLn('Real ', X:0:1);
end;

procedure UnitReal(X: Double);
begin
  WriteLn('Double ', X:0:1);
end;

procedure UnitVarReal(var X: Real);
begin
  X := X + 1;
end;

procedure UnitVarDouble(var X: Double);
begin
  X := X + 1;
end;

end.
