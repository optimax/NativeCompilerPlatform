unit Broken;
{ UsesBroken's unit: Missing, at line 12, column 22, is undeclared. }
interface

function Twice(N: Integer): Integer;

implementation

function Twice(N: Integer): Integer;
begin
  Result := N * 2;
  Result := Result + Missing;
end;

end.
