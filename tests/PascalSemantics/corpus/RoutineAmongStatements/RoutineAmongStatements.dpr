program RoutineAmongStatements;

{ A routine where a statement starts, read as an anonymous method as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: A
  Unit's Sections After initialization and finalization Read as dcc64"): its name E2070, its declarations and block
  bound; after a routine's statements whose end is missing, the routines after it and the program's block read as its
  statements, the dot after their end E2671, its end and semicolon missing at the end of file. Written for these
  checks. }

var
  X: Integer;

procedure A;
begin
  X := 1;
procedure B;
var
  L: Integer;
begin
  L := 'a';
  X := Missing1;
end;
  X := Missing2;
procedure C;
begin
  X := 'b';
end;
begin
  X := 'c';
end.
