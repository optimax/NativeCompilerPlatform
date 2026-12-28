program LoopValueAtEndOfFile;

// H2077 for a for loop's variable given a value nothing reads, before the error at the end of the file where the
// main block's end is missing, as dcc64 37.0 hints it.

procedure R;
var
  K: Integer;
begin
  for K := 1 to 2 do ;
  K := 5;
end;

begin
  WriteLn(1);
