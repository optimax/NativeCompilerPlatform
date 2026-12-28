unit OutsideMid;

{ TBase's descendant in a unit of its own, between TBase and VisibilityFromOutside's classes (TO-DO-PAS "Native Pascal:
  E2003 and E2362 for Private and Protected Members Used From Outside"). }

interface

uses
  OutsideBase;

type
  TMid = class(TBase)
  end;

implementation

end.
