program RunErrorDivision;
{ A division by zero in a program without SysUtils (TO-DO-PAS "Native Pascal: Runtime Errors Without SysUtils as
  dcc64's"): no runtime error; the process ends at once with Windows' code for an integer division by zero, neither a
  bare except nor the program's finalization running, and 'dividing', which Output holds, never written, as dcc64 37.0's
  program ends with its output redirected; the finally part runs first, as dcc64's does, what it writes lost with
  Output's buffer (TO-DO-PAS "Native Pascal: finally Parts Run Before a Crash Without SysUtils, and the Standard Files'
  InOutFunc and FlushFunc, as dcc64"; CrashFinallyDivision). }
var
  N: Integer;
begin
  N := ParamCount;
  WriteLn('dividing');
  try
    try
      WriteLn(10 div N);
    finally
      WriteLn('finally: lost with Output''s buffer');
    end;
  except
    WriteLn('not reached: except');
  end;
  WriteLn('not reached');
end.
(* Output:
*)
(* ExitCode: -1073741676 *)
