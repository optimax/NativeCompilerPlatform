unit UnnamedManagedGlobalsQuiet;

{ A unit of UnnamedManagedGlobals of which nothing is named and which has neither an initialization nor a finalization
  section: its globals are initialized and finalized all the same. }

interface

uses
  UnnamedManagedGlobalsLog;

var
  W: TR;

implementation

var
  WI: TR;

end.
