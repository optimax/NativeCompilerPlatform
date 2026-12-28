program TypeAfterTypeRecord;
{ A record after type, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: A Type Declaration's Last Errors, as dcc64"):
  "Identifier expected" at record, the field's name the type's, E2003 as no scope declares it and declared then, its
  colon "';' expected" and skipped, the field's type the next declaration's name, its = wanted at the semicolon, the
  record's end the program's, "'.' expected" after it, the declarations up to the next section skipped. Written for
  these checks; dcc64 37.0's lines. }
{$APPTYPE CONSOLE}

type
  TA = type record X: Integer; end;
  TAfter = Integer;

var
  I: Integer;
  X: TAfter;

begin
  I := 'a';
  X := 'b';
end.
