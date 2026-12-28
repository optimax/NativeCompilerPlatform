unit StringCharacterReferencesUnit;
{ A unit's routine and method that change a string's character by Inc and through a var parameter of a typecast of it
  (StringCharacterReferences). }

interface

type
  TUnitObj = class
    S: string;
    procedure Bump(I: Integer);
  end;

procedure UnitBump(var S: string; var A: AnsiString);

implementation

procedure Twice(var W: Word);
begin
  W := W + 2;
end;

procedure UnitBump(var S: string; var A: AnsiString);
begin
  Inc(Word(S[1]));
  Twice(Word(S[2]));
  Dec(Byte(A[3]));
  Inc(A[4]);
end;

procedure TUnitObj.Bump(I: Integer);
begin
  Inc(Word(S[I]), 3);
  Twice(Word(S[I + 1]));
end;

end.
