unit UnitSectionsRepeated;

{ A second initialization in a unit, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: A Unit's Sections After
  initialization and finalization Read as dcc64"): after a semicolon "Statement expected" and "'END' expected", the
  section read on after it, its statements bound. Written for these checks. }

interface

implementation

var
  I: Integer;

initialization
  I := 1;
initialization
  I := Missing1;
  I := 'a';
end.
