program ErrorKind;
{ System's Error in a program that does not use SysUtils (TO-DO-PAS "Native Pascal: System Routines npas Lacks"), as
  dcc64 37.0's program runs it: the runtime error of the kind (228 for reIntfCastError), which ends the program, the
  finally part around it not running. }

{$APPTYPE CONSOLE}

begin
  WriteLn(SizeOf(TRuntimeError), ' ', Ord(High(TRuntimeError)), ' ', Ord(reVarTypeCast));
  try
    Error(reIntfCastError);
  finally
    WriteLn('not reached: finally');
  end;
  WriteLn('not reached');
end.

(* Output:
1 28 15
Runtime error 228 at 00007FF7B0D8F79B
*)
(* ExitCode: 228 *)
