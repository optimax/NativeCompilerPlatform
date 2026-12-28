program UsesTwoFiles;

{ Two units of one name, each named by its .nlib file and given a short name (TO-DO-PAS "Native Pascal: Units of One Name
  From Two Modules"): Delphi's uses X in 'file' extended to .nlib files; no --reference names their modules. }

{$APPTYPE CONSOLE}

uses
  Awesome.Text in 'VendorA.nlib' as TextA,
  Awesome.Text in 'VendorB.nlib' as TextB;

begin
  WriteLn(TextA.Vendor, ': ', TextA.DoThis);
  WriteLn(TextB.Vendor, ': ', TextB.DoThis);
end.
