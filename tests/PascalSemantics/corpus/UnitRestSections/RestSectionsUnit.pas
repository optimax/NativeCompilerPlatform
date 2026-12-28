unit RestSectionsUnit;
{ Its end; after its initialization section, a second initialization after it (UnitRestSections.dpr). }

interface

implementation

var
  G: Integer;

initialization
  G := 1;
end;

procedure Q;
begin
  X := 1;
end;

initialization
  Z := 1;
finalization
  W := 1;
end.
