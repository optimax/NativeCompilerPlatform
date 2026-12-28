program LabelsAtEndOfFile;

// E2074 for a label a routine declares and jumps to but never sets, at the routine's end, and E2065 for a forward
// routine never implemented, after the errors at the end of the file where the main block's end is missing, as dcc64
// 37.0 reports them.

procedure Fwd; forward;

procedure P;
label L1;
var
  K: Integer;
begin
  for K := 1 to 2 do ;
  K := 5;
  goto L1;
end;

begin
  WriteLn(1);
