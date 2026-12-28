program DeprecatedUnits;

{$APPTYPE CONSOLE}

// Units declared deprecated (with and without a message), platform, experimental or library, named in a uses clause, as
// dcc64 37.0 warns of them (TO-DO-PAS "Native Pascal: W1000 for a Deprecated Symbol"): W1006, the message not given,
// W1005, W1007 and W1004, at the unit's name; {$WARN UNIT_DEPRECATED OFF} leaves W1006 out. Their symbols' uses warn of
// nothing. dcc64's lines. Written for these checks.

uses
  DeprecatedUnitA,
  DeprecatedUnitB,
  DeprecatedUnitC,
  DeprecatedUnitD,
  DeprecatedUnitE,
  {$WARN UNIT_DEPRECATED OFF}
  DeprecatedUnitF;

begin
  UA;
  DeprecatedUnitA.UA;
  WriteLn(KB + KC + KD + KE + KF);
end.
