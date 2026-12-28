program BeginMissingAtEndInUnit;

{$APPTYPE CONSOLE}

// A used unit's routines whose blocks their declarations end at end, as dcc64 37.0 reads them (TO-DO-PAS "Native Pascal: A
// Record Helper's Missing end Before a Type, and an Enumeration Among a Field's Names, as dcc64", its probes): the first's
// "BEGIN expected but END found" at the semicolon after its end, the second's nothing after that error, then F2063. dcc64's
// lines. Written for these checks.

uses
  BeginMissingAtEndU;

begin
  B;
end.
