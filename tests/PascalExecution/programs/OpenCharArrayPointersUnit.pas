unit OpenCharArrayPointersUnit;
{ A unit's routine that takes an open array of AnsiChar as a pointer to its first character (OpenCharArrayPointers). }

interface

function UnitThird(const A: array of AnsiChar): AnsiChar;

implementation

function UnitThird(const A: array of AnsiChar): AnsiChar;
var
  P: PAnsiChar;
begin
  P := A + 2;
  if P - A = 2 then Result := P^ else Result := '?';
end;

end.
