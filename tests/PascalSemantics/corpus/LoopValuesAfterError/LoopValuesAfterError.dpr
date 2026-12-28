program LoopValuesAfterError;

{$APPTYPE CONSOLE}

(* H2077 for a for loop's variable assigned and never used is given at a routine's end only where no error has been
  reported before it, as dcc64 37.0 gives it (TO-DO-PAS "Native Pascal: H2077 for a for Loop's Variable Assigned and Never
  Used", its probes): the routine before the error hinted, the routine of the error and those after it not. *)

procedure Before;
var
  I: Integer;
begin
  for I := 1 to 2 do
    Write(I);
  I := 5;
end;

procedure WithError;
var
  I: Integer;
begin
  for I := 1 to 2 do
    Write(I);
  I := 5;
  Undeclared1;
end;

procedure After;
var
  I: Integer;
begin
  for I := 1 to 2 do
    Write(I);
  I := 5;
end;

begin
  Before;
  WithError;
  After;
end.
