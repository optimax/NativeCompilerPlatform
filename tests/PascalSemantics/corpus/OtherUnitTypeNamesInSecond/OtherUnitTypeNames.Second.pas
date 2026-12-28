unit OtherUnitTypeNames.Second;

{ The second unit of OtherUnitTypeNames, of a dotted name: in E2010 the first unit's types after that unit's name,
  its own without its name, as dcc64 37.0 names them compiling the unit; in the program after its whole name. }

interface

uses OtherUnitTypeNamesUnit;

type
  TOther = record Y: Integer; end;

var
  WRec: TRec;
  WOther: TOther;
  DE: (dea, deb);

procedure Check2;

implementation

var
  J: Integer;

procedure Check2;
begin
  J := WRec;
  J := WOther;
  J := VEnum;
  J := DE;
  J := UB.G;
end;

end.
