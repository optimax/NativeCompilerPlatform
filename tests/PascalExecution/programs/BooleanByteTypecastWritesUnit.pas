unit BooleanByteTypecastWritesUnit;
{ A unit's routine that writes a Boolean's byte through Byte(B) := X (BooleanByteTypecastWrites). }

interface

procedure UnitByte(X: Byte; out Bt: Byte; out NotFalse, Taken: Boolean);

implementation

procedure UnitByte(X: Byte; out Bt: Byte; out NotFalse, Taken: Boolean);
var
  B: Boolean;
begin
  Byte(B) := X;
  Bt := PByte(@B)^;
  NotFalse := B <> False;
  Taken := False;
  if B then Taken := True;
end;

end.
