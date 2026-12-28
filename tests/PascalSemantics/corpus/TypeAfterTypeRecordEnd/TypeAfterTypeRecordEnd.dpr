program TypeAfterTypeRecordEnd;
{ A packed record after type, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: A Type Declaration's Last Errors, as
  dcc64"): "Identifier expected" at packed, packed and record skipped, the record's end "';' expected" and the
  program's, the declarations after it up to the next section skipped. Written for these checks; dcc64 37.0's lines. }
{$APPTYPE CONSOLE}

type
  TA = type packed record end;
  TAfter = Integer;

var
  I: Integer;
  X: TAfter;

begin
  I := 'a';
  X := 'b';
end.
