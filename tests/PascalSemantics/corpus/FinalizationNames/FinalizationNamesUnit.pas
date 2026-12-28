unit FinalizationNamesUnit;
{ FinalizationNames' unit: its own finalization named in its finalization section, as dcc64 37.0 takes it. }

interface

procedure Run;

implementation

procedure Run;
begin
end;

initialization
finalization
  FinalizationNamesUnit.finalization;
end.
