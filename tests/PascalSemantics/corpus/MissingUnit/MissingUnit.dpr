program MissingUnit;
{ F2613, a unit found nowhere (TO-DO-PAS "Native Pascal: Symbols, Scopes and Units"): fatal, so nothing after it is
  reported, as in DCC. Written for these checks. }

uses
  Nowhere;

begin
  Undeclared;
end.
