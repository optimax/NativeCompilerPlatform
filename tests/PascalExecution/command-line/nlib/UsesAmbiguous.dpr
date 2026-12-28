program UsesAmbiguous;

{ A unit of one name from two modules that the source does not tell apart: NP0004 (TO-DO-PAS "Native Pascal: Units of One
  Name From Two Modules"). }

{$APPTYPE CONSOLE}

uses
  Awesome.Text;

begin
  WriteLn(DoThis);
end.
