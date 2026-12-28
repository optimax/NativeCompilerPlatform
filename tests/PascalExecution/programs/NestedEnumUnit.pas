unit NestedEnumUnit;

{ The unit of NestedEnumNames: a class's, a record's, a nested class's, a generic class's and an anonymous field type's
  enumerations, whose names the unit and the program see; a scoped one, whose names they do not; the unit's own
  routines naming them. }

interface

type
  TBase = class
  type
    TKind = (kA, kB, kC, kD);
  public
    K: TKind;
    function Twice: Integer;
  end;

  TRec = record
  type
    TShade = (rRed, rGreen, rBlue);
  public
    C: TShade;
  end;

{$SCOPEDENUMS ON}
  TScoped = class
  type
    TMode = (mOne, mTwo, mThree);
  end;
{$SCOPEDENUMS OFF}

  TOuter = class
  type
    TInner = class
    type
      TDeep = (dX, dY, dZ);
    end;
  end;

  TBox = class
    State: (sIdle, sBusy, sDone);
  end;

  TPair = record
    Side: (pLeft, pRight);
  end;

  TGen<T> = class
  type
    TGenKind = (gA, gB, gC);
  public
    Value: T;
  end;

function InUnit: Integer;
function KindName(K: TBase.TKind): string;
function Hidden: Integer;

implementation

type
  THidden = class
  type
    THiddenKind = (hA, hB, hC);
  end;

function TBase.Twice: Integer;
begin
  Result := Ord(kD) * 2;
end;

function InUnit: Integer;
begin
  Result := Ord(kC) * 10 + Ord(rBlue);
end;

function KindName(K: TBase.TKind): string;
begin
  case K of
    kA: Result := 'kA';
    kB: Result := 'kB';
    kC: Result := 'kC';
  else
    Result := 'kD';
  end;
end;

function Hidden: Integer;
begin
  Result := Ord(hC);
end;

end.
