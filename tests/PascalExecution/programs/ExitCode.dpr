program ExitCodes;
{ The program returns ExitCode; Exit in the main block ends it. }
begin
  WriteLn('exit code 5');
  ExitCode := 5;
  if ExitCode = 5 then
    Exit;
  WriteLn('never');
end.

(* Output:
exit code 5
*)
(* ExitCode: 5 *)
