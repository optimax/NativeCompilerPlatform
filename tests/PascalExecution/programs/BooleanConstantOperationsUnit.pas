unit BooleanConstantOperationsUnit;
{ A unit of BooleanConstantOperations: Boolean typecasts' constants with not, and, or and Succ, declared in a unit and
  tested in a condition in its own routine and in the program. }

interface

const
  KUnitOr = Boolean(256) or False;
  KUnitAnd = Boolean(5) and Boolean(2);
  KUnitNot = not Boolean(256);

procedure UnitTests;

implementation

procedure UnitTests;
var
  N: Integer;
begin
  if KUnitOr then WriteLn('unit if KUnitOr: yes') else WriteLn('unit if KUnitOr: no');
  if KUnitNot then WriteLn('unit if KUnitNot: yes') else WriteLn('unit if KUnitNot: no');
  WriteLn('unit Ord: ', Ord(KUnitOr), ' ', Ord(KUnitAnd), ' ', Ord(KUnitNot), ' ', Byte(KUnitAnd), ' ', KUnitOr, ' ', KUnitAnd);
  N := 0;
  repeat
    Inc(N);
    if N > 2 then Break;
  until not KUnitOr;
  WriteLn('unit repeat until not KUnitOr: ', N);
end;

end.
