unit AlsoBroken;
{ UsesTwoBroken's second unit: Missing2, at line 12, column 22, is undeclared. }
interface

function Thrice(N: Integer): Integer;

implementation

function Thrice(N: Integer): Integer;
begin
  Result := N * 3;
  Result := Result + Missing2;
end;

end.
