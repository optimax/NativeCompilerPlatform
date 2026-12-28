program VarSectionBeforeRoutine;

{$APPTYPE CONSOLE}

// A var section that a routine's heading follows at once, read as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: A Record
// Helper's Missing end Before a Type, and an Enumeration Among a Field's Names, as dcc64", its probes): "Identifier
// expected" at the heading, which is skipped up to its semicolon, the section read on after it, forward there a variable's
// name ("',' or ':' expected" at its semicolon) and the heading after it its type, a procedural type, B E2070; the begin and
// end after it the program's block, "'.' expected" at its semicolon, the declarations and the block after it read on, the
// routine undeclared. dcc64's lines. Written for these checks.

var
procedure B; forward;
procedure B;
begin
end;

var
  J: Integer;
begin
  B;
  J := 'a';
end.
