program IOErrorHalt;
{ An I/O error under $I+ where the program does not use SysUtils (TO-DO-PAS "Native Pascal: Text Files, Read and
  ReadLn"), as Delphi's: the program ends with the runtime error of its code, its exit code, its finalization run. }
var
  F: Text;

begin
  WriteLn('before');
  AssignFile(F, ParamStr(0) + '.missing');
  Reset(F);
  WriteLn('not here');
end.

(* ExitCode: 2 *)
(* Output:
before
Runtime error   2 at 00007FF76A88F5CC
*)
