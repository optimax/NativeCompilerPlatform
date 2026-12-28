program UsesTwinDelegates;

{ Each of two units of one name implementing an interface by a property of a class type, its class made by the program
  and by a unit built against it: each twin's delegating functions ($deleg.) named under its prefix (TO-DO-PAS "Native
  Pascal: A Twin Unit's Interface Thunks Renamed by UnitLibrary.OwnNames"). }

{$APPTYPE CONSOLE}

uses
  VendorA.Shared.Shapes, VendorB.Shared.Shapes, Shared.UseA, Shared.UseB;

var
  A: VendorA.Shared.Shapes.IArea;
  B: VendorB.Shared.Shapes.IArea;
begin
  A := VendorA.Shared.Shapes.TBox.Create;
  B := VendorB.Shared.Shapes.TBox.Create;
  WriteLn(A.Area, ' ', B.Area, ' ', Shared.UseA.BoxArea, ' ', Shared.UseB.BoxArea);
  WriteLn(Shared.UseA.SquareArea(3), ' ', Shared.UseB.SquareArea(3));
end.
