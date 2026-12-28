unit InitAtFinalizationUnit;

interface

implementation

procedure P;
begin
end;

var
  I: Integer;

initialization
  I := 1;
  P do
  I := 'a';
finalization
  I := 'b';
end.
