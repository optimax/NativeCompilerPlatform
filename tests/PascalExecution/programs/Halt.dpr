program Halting;
{ Halt ends the program at once with its exit code, after what Write wrote. }

procedure Stop;
begin
  WriteLn('stopping');
  Halt(3);
  WriteLn('never');
end;

begin
  Write('before ');
  Stop;
  WriteLn('never');
end.

(* Output:
before stopping
*)
(* ExitCode: 3 *)
