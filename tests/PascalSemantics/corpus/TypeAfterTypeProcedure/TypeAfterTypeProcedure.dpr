program TypeAfterTypeProcedure;
{ A procedural type after type, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: A Type Declaration's Last Errors, as
  dcc64"): reference a type's name no scope declares, to "';' expected", procedure ending the section, a routine's
  heading without its name. Written for these checks; dcc64 37.0's lines. }
{$APPTYPE CONSOLE}

type
  TA = type reference to procedure;
  TAfter = Integer;

var
  I: Integer;
  X: TAfter;

begin
  I := 'a';
  X := 'b';
end.
