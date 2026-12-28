program UsesTwinQueries;

{ Each of two units of one name's interfaces asked of an object by as, by a unit built against it and by the program, a
  COM interface into a place: each twin's queries ($as., $asinto.) named under its prefix (TO-DO-PAS "Native Pascal: A
  Twin Unit's Interface Thunks Renamed by UnitLibrary.OwnNames"). }

{$APPTYPE CONSOLE}

uses
  VendorA.Shared.Shapes, VendorB.Shared.Shapes, Shared.UseA, Shared.UseB;

var
  X: IInterface;
  B: VendorB.Shared.Shapes.IArea;
begin
  X := VendorA.Shared.Shapes.TSquare.Create(2);
  WriteLn(Shared.UseA.AreaOf(X), ' ', Shared.UseA.SidesOf(X));
  X := VendorB.Shared.Shapes.TSquare.Create(2);
  B := X as VendorB.Shared.Shapes.IArea;
  WriteLn(Shared.UseB.AreaOf(X), ' ', Shared.UseB.SidesOf(X), ' ', B.Area);
end.
