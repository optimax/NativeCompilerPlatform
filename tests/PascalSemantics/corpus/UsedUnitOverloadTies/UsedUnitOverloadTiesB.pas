unit UsedUnitOverloadTiesB;

interface

procedure X(N: Integer); overload;
procedure X(const S: string); overload;

implementation

procedure X(N: Integer); begin end;
procedure X(const S: string); begin end;

end.
