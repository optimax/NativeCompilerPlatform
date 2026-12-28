program ErrorBeyondKinds;
{ System's Error of a value beyond TRuntimeError's kinds in a program that does not use SysUtils (TO-DO-PAS "Native
  Pascal: System Routines npas Lacks"), as dcc64 37.0's program runs it: of the value's low 7 bits, 200 72, the runtime
  error of the bits themselves where they are beyond the kinds. }

{$APPTYPE CONSOLE}

var
  Kind: TRuntimeError;

begin
  Kind := TRuntimeError(200);
  WriteLn('before');
  Error(Kind);
  WriteLn('not reached');
end.

(* Output:
before
Runtime error  72 at 00007FF62A8DF243
*)
(* ExitCode: 72 *)
