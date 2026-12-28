program SectionWordStartsBlockInUnit;

{$APPTYPE CONSOLE}

// A used unit's routines whose declarations end at finalization or initialization, as dcc64 37.0 reads them: the word
// starts the routine's block, its statements bound; the last routine's end. its own, "';' expected but '.' found", then
// "Declaration expected" at the end of file, and F2063.

uses
  SectionWordStartsBlockU;

begin
  Q;
end.
