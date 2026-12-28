unit StatementWordUnit;

interface

procedure Run;

implementation

var
  I: Integer;

procedure Run;
begin
  I := 1
  try I := 2; finally end;
  I := 'b';
end;

procedure Later;
begin
  I := 'c';
end;

end.
