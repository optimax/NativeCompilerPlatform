unit AbsoluteOverFieldsUnit;

{ A unit's record variable, overlaid by AbsoluteOverFields' variable through its unit's name. Written for these checks. }

interface

type
  TUnitRec = record A, B: Word; end;

var
  UR: TUnitRec;

implementation

end.
