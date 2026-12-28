program UsesTwinComQueries;

{ Each of two units of one name's COM interfaces asked of another of its COM interfaces by as, by a unit built against it
  and by the program: each twin's COM queries ($comqi., $comas., $comasinto.) named under its prefix (TO-DO-PAS "Native
  Pascal: A Twin Unit's Interface Thunks Renamed by UnitLibrary.OwnNames"). }

{$APPTYPE CONSOLE}

uses
  VendorA.Shared.Shapes, VendorB.Shared.Shapes, Shared.UseA, Shared.UseB;

var
  SidesA: VendorA.Shared.Shapes.ISides;
  SidesB: VendorB.Shared.Shapes.ISides;
  Corners: VendorB.Shared.Shapes.ICorners;
begin
  SidesA := VendorA.Shared.Shapes.TSquare.Create(1);
  SidesB := VendorB.Shared.Shapes.TSquare.Create(1);
  Corners := SidesB as VendorB.Shared.Shapes.ICorners;
  WriteLn(Shared.UseA.CornersOf(SidesA), ' ', Shared.UseB.CornersOf(SidesB), ' ', Corners.Corners);
end.
