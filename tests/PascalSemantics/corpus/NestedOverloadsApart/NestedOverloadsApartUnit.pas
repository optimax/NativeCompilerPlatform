unit NestedOverloadsApartUnit;

interface

procedure UP(const S: string); overload;
procedure UQ(const S: string); overload;

implementation

procedure UP(const S: string); begin end;
procedure UQ(const S: string); begin end;

end.
