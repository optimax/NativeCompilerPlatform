program UsesTwinAddresses;

{ Each of two units of one name's routine's address taken by a unit built against it and by the program, called through
  a pointer and as a TMethod's code: each twin's address thunks ($address., $method.) named under its prefix (TO-DO-PAS
  "Native Pascal: A Twin Unit's Interface Thunks Renamed by UnitLibrary.OwnNames"). }

{$APPTYPE CONSOLE}

uses
  VendorA.Shared.Shapes, VendorB.Shared.Shapes, Shared.UseA, Shared.UseB;

type
  TScale = function(N: Integer): Integer;

var
  P: Pointer;
begin
  P := @VendorB.Shared.Shapes.Scale;
  WriteLn(Shared.UseA.Scaled(5), ' ', Shared.UseB.Scaled(5), ' ', TScale(P)(4));
  WriteLn(Shared.UseA.ScaledByMethod(5), ' ', Shared.UseB.ScaledByMethod(5));
end.
