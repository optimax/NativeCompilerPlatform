program RunErrorOverflow;
{ The least Integer divided by -1 in a program without SysUtils (TO-DO-PAS "Native Pascal: Runtime Errors Without
  SysUtils as dcc64's"): no runtime error; the process ends at once with Windows' code for an integer overflow, and what
  Output holds never written, as dcc64 37.0's program ends with its output redirected. }
var
  M, N: Integer;
begin
  M := Low(Integer);
  N := ParamCount - 1;
  WriteLn(M div 2);
  WriteLn(M div N);
  WriteLn('not reached');
end.
(* Output:
*)
(* ExitCode: -1073741675 *)
