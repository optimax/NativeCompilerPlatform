unit OtherUnitTypeNames.Second;

{ The second unit of OtherUnitTypeNames, of a dotted name: its types named in the program after its whole name. Without
  errors, so that dcc64 37.0 compiles the program after it (TO-DO-PAS "Native Pascal: F2063 After a Used Unit's Errors"):
  OtherUnitTypeNamesInSecond gives its own code's E2010s. }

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
  J := 2;
end;

end.
