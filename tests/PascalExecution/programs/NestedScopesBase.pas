unit NestedScopesBase;
{ The ancestor and the names of another unit for NestedTypeScopes: a class nesting two enumerations, a constant and a
  field; an enumeration the program names, one it declares too, and one only a class's nested type of its name
  shadows. }

interface

type
  TBase = class
  public
    type
      TStyle = (bsPush, bsLink);
      TKind = (kA, kB, kC, kD);
    const
      Limit = 7;
    var
      Field: Integer;
  end;

  TOther = (otX, otY, otZ, otW, otV);
  TSecond = (sX, sY);
  TThird = (tX, tY, tZ, tW, tV, tU, tT, tS, tR, tQ, tP);

implementation

end.
