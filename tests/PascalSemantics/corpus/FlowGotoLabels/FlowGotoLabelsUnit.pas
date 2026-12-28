unit FlowGotoLabelsUnit;

{ A unit's initialization with a goto: W1036 at the finalization where only the goto brings the read no value
  (FlowGotoLabels). }

interface

procedure Touch;

implementation

var
  G, H: Integer;

label L;

procedure Touch;
begin
end;

initialization
  if ParamCount > 0 then goto L;
  G := 5;
L:
  WriteLn(G);
  WriteLn(H);
finalization
  WriteLn(1);
end.
