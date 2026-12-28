program FinalizationAfterBegin;
{ A unit whose initialization is begin, followed by finalization, as dcc64 37.0 refuses it (TO-DO-PAS "Native Pascal:
  finalization Without initialization Refused as dcc64"): "'END' expected but 'FINALIZATION' found" at the keyword, the
  section read on after it; the program that uses it F2063 at its name. }
{$APPTYPE CONSOLE}

uses
  FinalizationAfterBeginUnit;

begin
  Note;
end.
