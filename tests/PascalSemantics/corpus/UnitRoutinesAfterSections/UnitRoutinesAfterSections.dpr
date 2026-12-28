unit UnitRoutinesAfterSections;

{ Routines after a unit's initialization, as dcc64 37.0 reads them (TO-DO-PAS "Native Pascal: A Unit's Sections After
  initialization and finalization Read as dcc64"): each as an anonymous method, its name an unknown directive (E2070),
  a function's E2023 without its result, its parameters skipped up to the semicolon, its declarations and block bound;
  procedure without a name "Declaration expected" at its semicolon; a compound statement's dot after them E2671.
  Written for these checks. }

interface

implementation

var
  I: Integer;

initialization
  I := 1;
procedure P(A: Integer);
var
  L: Integer;
begin
  L := 'a';
  A := 1;
end;
function F: Integer;
begin
  Result := 'b';
  I := Missing1;
end;
procedure;
begin
  I := 'c';
end;
begin
  I := Missing2;
end.
