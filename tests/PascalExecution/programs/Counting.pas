unit Counting;
{ The unit UsesUnit.dpr uses. }

interface

var
  Counted: Integer;

procedure Count(N: Integer);
function Twice(N: Integer): Integer;

implementation

procedure Count(N: Integer);
begin
  Inc(Counted, N);
end;

function Twice(N: Integer): Integer;
begin
  Result := N * 2;
end;

initialization
  Counted := 100;
end.
