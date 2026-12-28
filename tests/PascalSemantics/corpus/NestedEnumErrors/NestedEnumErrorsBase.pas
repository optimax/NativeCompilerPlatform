unit NestedEnumErrorsBase;

{ The unit of NestedEnumErrors: a class's nested enumeration, another class's, a record's, a scoped one, and one of the
  implementation's. Without errors, so that dcc64 37.0 compiles the program after it (TO-DO-PAS "Native Pascal: F2063
  After a Used Unit's Errors"): NestedEnumErrorsInUnit gives the E2004s of names declared again after a nested one. }

interface

type
  TBase = class
  type
    TKind = (kA, kB);
  end;

const
  kC = 5;

type
  TSecond = class
  type
    TOther = (kY, kZ);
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
