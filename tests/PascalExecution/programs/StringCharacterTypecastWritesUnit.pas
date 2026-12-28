unit StringCharacterTypecastWritesUnit;
{ A unit's routine that writes a byte string's character through Byte(A[I]) := X (StringCharacterTypecastWrites). }

interface

procedure UnitWrite(var A: AnsiString; I: Integer; X: Byte);

implementation

procedure UnitWrite(var A: AnsiString; I: Integer; X: Byte);
begin
  Byte(A[I]) := X;
  ShortInt(A[I + 1]) := -X;
end;

end.
