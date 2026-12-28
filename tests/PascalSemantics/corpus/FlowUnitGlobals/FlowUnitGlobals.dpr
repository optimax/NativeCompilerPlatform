program FlowUnitGlobals;

{ A unit's implementation's globals at the unit's end: its initialization's data flow (begin ... end. too), those a
  routine or the finalization names read and given values by every call and read after it; its interface's globals
  not followed; H2164 of those nothing in the unit names.
  (TO-DO-PAS "Native Pascal: H2077, H2164 and W1037 for Every Variable, as dcc64" and "Native Pascal: W1036 for a
  Variable That Might Not Have Been Initialized", their probes of dcc64 37.0.) }

{$APPTYPE CONSOLE}

uses FlowUnitA, FlowUnitB, FlowUnitC;

begin
end.
