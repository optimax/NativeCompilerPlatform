unit NestedScopeBase;
{ The ancestor for NestedScopeErrors: a class nesting three enumerations. }

interface

type
  TBase = class
  public
    type
      TKind = (kA, kB, kC);
      TMode = (mA, mB);
      TSort = (sA, sB, sC, sD);
  end;

implementation

end.
