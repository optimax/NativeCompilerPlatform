program UsesTwinThunks;

{ Two units of one name whose classes implement interfaces through methods that are not virtual, each class made by its
  unit's code and by the program, which lowers the class too: each twin's interface thunks ($intf.) named under its
  prefix in its code as in the program's (TO-DO-PAS "Native Pascal: A Twin Unit's Interface Thunks Renamed by
  UnitLibrary.OwnNames"). }

{$APPTYPE CONSOLE}

uses
  VendorA.Shared.Shapes, VendorB.Shared.Shapes;

var
  A, MadeA: VendorA.Shared.Shapes.IArea;
  B, MadeB: VendorB.Shared.Shapes.IArea;
  SidesA: VendorA.Shared.Shapes.ISides;
  SidesB: VendorB.Shared.Shapes.ISides;
begin
  A := VendorA.Shared.Shapes.TSquare.Create(2);
  B := VendorB.Shared.Shapes.TSquare.Create(2);
  MadeA := VendorA.Shared.Shapes.NewArea(3);
  MadeB := VendorB.Shared.Shapes.NewArea(3);
  WriteLn(A.Area, ' ', B.Area, ' ', MadeA.Area, ' ', MadeB.Area);
  SidesA := VendorA.Shared.Shapes.TSquare.Create(1);
  SidesB := VendorB.Shared.Shapes.TSquare.Create(1);
  WriteLn(SidesA.Sides, ' ', SidesB.Sides);
end.
