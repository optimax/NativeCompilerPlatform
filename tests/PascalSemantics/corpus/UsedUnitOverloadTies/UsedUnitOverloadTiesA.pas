unit UsedUnitOverloadTiesA;

interface

procedure X(N: Integer); overload;
procedure UQ(N: Integer); overload;
procedure UQ(const S: string); overload;

implementation

procedure X(N: Integer); begin end;
procedure UQ(N: Integer); begin end;
procedure UQ(const S: string); begin end;

end.
