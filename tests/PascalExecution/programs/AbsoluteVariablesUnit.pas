unit AbsoluteVariablesUnit;

{ The unit of tests\PascalExecution's AbsoluteVariables (TO-DO-PAS "Native Pascal: absolute Over a Variable of Another
  Type or a Local"): a global and an absolute one over it of another type, which the program overlays in turn, and a
  routine with an absolute local over its parameter. }

interface

var
  UG: Integer;
  UB: Byte absolute UG;

function LowWord(Value: Cardinal): Word;

implementation

function LowWord(Value: Cardinal): Word;
var
  Words: array[0..1] of Word absolute Value;
begin
  Result := Words[0];
  Words[1] := 0;
  if Value > $FFFF then Result := 0;
end;

end.
