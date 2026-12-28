program UsesTwinNamedSecond;

{ Awesome.Extra, built against VendorA's Awesome.Text, beside the two units of that name with VendorB's named first: its
  view binds to VendorA's by the hash its manifest names, whichever the uses clause names first (TO-DO-PAS "Native
  Pascal: F2051 for a Unit Built Against a Twin Named Second in the Uses Clause"); an unqualified name is the last
  unit's, VendorA's here. }

{$APPTYPE CONSOLE}

uses
  VendorB.Awesome.Text, VendorA.Awesome.Text, Awesome.Extra;

var
  A: TGreeter;
  P: TPoint;
begin
  WriteLn(Twice);
  WriteLn(DoThis);
  WriteLn(VendorB.Awesome.Text.DoThis);
  A := TGreeter.Create;
  WriteLn(A.Greet('Ann'), ' ', TObject(A) is VendorA.Awesome.Text.TGreeter, ' ', TObject(A) is VendorB.Awesome.Text.TGreeter);
  A.Free;
  P := Origin;
  WriteLn(SizeOf(P), ' ', SizeOf(VendorB.Awesome.Text.TPoint), ' ', P.X + P.Y);
  WriteLn(VendorA.Awesome.Text.Vendor, ' ', VendorA.Awesome.Text.Calls, ', ', VendorB.Awesome.Text.Vendor, ' ', VendorB.Awesome.Text.Calls);
end.
