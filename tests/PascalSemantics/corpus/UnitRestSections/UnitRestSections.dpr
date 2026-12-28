program UnitRestSections;
{ A used unit's end; after its initialization section, as dcc64 37.0 reads it: that section's hint, "'.' expected" at
  the semicolon, the routine, the initialization and the finalization after it read once more, their statements bound;
  then F2063 (TO-DO-PAS "Native Pascal: W1011 After a Unit's Final Dot Written as a Semicolon, as dcc64"). Written for
  these checks; the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

uses
  RestSectionsUnit;

begin
end.
