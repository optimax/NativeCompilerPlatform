unit NestedEnumErrorsBase;

{ The unit of NestedEnumErrors: a class's nested enumeration whose names a later constant and another class's
  enumeration declare again (E2004 on dcc64 37.0's lines), a record's, a scoped one, and one of the implementation's. }

interface

type
  TBase = class
  type
    TKind = (kA, kB);
  end;

const
  kA = 5;

type
  TSecond = class
  type
    TOther = (kB, kZ);
  end;

  TRec = record
  type
    TShade = (rRed, rGreen);
  end;

{$SCOPEDENUMS ON}
  TScoped = class
  type
    TMode = (mOne, mTwo);
  end;
{$SCOPEDENUMS OFF}

implementation

type
  THidden = class
  type
    THiddenKind = (hA, hB);
  end;

function Use: Integer;
begin
  Result := Ord(hB) + Ord(kZ);
end;

end.
