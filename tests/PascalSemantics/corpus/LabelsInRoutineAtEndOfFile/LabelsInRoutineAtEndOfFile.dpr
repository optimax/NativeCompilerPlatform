program LabelsInRoutineAtEndOfFile;

// E2074 for a label a routine declares and jumps to but never sets, and E2065 for a forward routine never
// implemented, among the errors at the end of the file where the routine's end is missing, as dcc64 37.0 reports them.

procedure Fwd; forward;

procedure P;
label L1;
var
  K: Integer;
begin
  for K := 1 to 2 do ;
  K := 5;
  goto L1;
