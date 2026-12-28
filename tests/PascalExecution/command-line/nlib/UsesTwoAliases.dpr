program UsesTwoAliases;

{ Two units of one name from two modules, each given a short name for this source (TO-DO-PAS "Native Pascal: Units of One
  Name From Two Modules"): uses VendorA.Awesome.Text as TextA. }

{$APPTYPE CONSOLE}

uses
  VendorA.Awesome.Text as TextA, VendorB.Awesome.Text as TextB;

var
  Greeter: TextA.TGreeter;
begin
  WriteLn(TextA.DoThis, ' | ', TextB.DoThis, ' | ', DoThis);
  Greeter := TextA.TGreeter.Create;
  WriteLn(Greeter.Greet('Cy'));
  Greeter.Free;
  WriteLn(TextA.Vendor, ' ', TextA.Calls, ', ', TextB.Vendor, ' ', TextB.Calls);
end.
