unit FlowInitializedGlobalsUnit;

{ A unit's implementation's globals declared with a value, not followed in its initialization (FlowInitializedGlobals). }

interface

procedure UnitGo;

implementation

var
  UG: Integer = 4;
  UH: Integer = 5;
  UN: Integer;

procedure UnitGo;
begin
  WriteLn(1);
end;

initialization
  UG := 6;
  WriteLn(UH);
  UH := 7;
  UN := 8;
end.
