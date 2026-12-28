unit BeginFinalizationUnit;
{ A begin section, then finalization, the end of file in its statements (UnitBeginFinalizationAtEndOfFile.dpr). }

interface

implementation

begin
  X := 1;
finalization
  Y := 1;
