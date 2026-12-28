program UsesTwoModules;

{ Two units of one name from two modules (TO-DO-PAS "Native Pascal: Units of One Name From Two Modules"), each named with
  its module in front, as npas --reference VendorA=... and VendorB=... name them; an unqualified name is the last unit's. }

{$APPTYPE CONSOLE}

uses
  VendorA.Awesome.Text, VendorB.Awesome.Text, Awesome.Extra;

var
  A: VendorA.Awesome.Text.TGreeter;
  B: VendorB.Awesome.Text.TGreeter;
  P: VendorA.Awesome.Text.TPoint;
  Q: VendorB.Awesome.Text.TPoint;
begin
  WriteLn(VendorA.Awesome.Text.DoThis);
  WriteLn(VendorB.Awesome.Text.DoThis);
  WriteLn(DoThis);
  WriteLn(Twice);
  A := VendorA.Awesome.Text.TGreeter.Create;
  B := VendorB.Awesome.Text.TGreeter.Create;
  WriteLn(A.Greet('Ann'), ' / ', B.Greet('Bob'), ' / ', B.Greet('Bea'));
  WriteLn(A.ClassName, ' ', B.ClassName, ' ', TObject(A) is VendorA.Awesome.Text.TGreeter, ' ', TObject(B) is VendorA.Awesome.Text.TGreeter);
  A.Free;
  B.Free;
  P := Origin;
  Q.Z := 3;
  WriteLn(SizeOf(P), ' ', SizeOf(Q), ' ', P.X + P.Y + Q.Z);
  WriteLn(VendorA.Awesome.Text.Vendor, ' ', VendorA.Awesome.Text.Calls, ', ', VendorB.Awesome.Text.Vendor, ' ', VendorB.Awesome.Text.Calls);
end.
