unit UnitFinalizationRepeated;

{ A second finalization in a unit, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: A Unit's Sections After
  initialization and finalization Read as dcc64"): "'END' expected", the section read on after it, its statements
  bound. Written for these checks. }

interface

implementation

var
  I: Integer;

initialization
  I := 1;
finalization
  I := 2;
finalization
  I := Missing1;
  I := 'a';
end.
