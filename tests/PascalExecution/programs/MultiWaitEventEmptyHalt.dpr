program MultiWaitEventEmptyHalt;
{ TMultiWaitEvent's WaitForAll of no events in a program without SysUtils: runtime error 210, an abstract method's, as
  dcc64 37.0's (TO-DO-PAS "Native Pascal: Winapi.Windows Without System.SysUtils, as dcc64's"). Written for these
  checks. }
{$APPTYPE CONSOLE}
uses
  System.Types;
begin
  Writeln('waiting');
  TMultiWaitEvent.WaitForAll([], 10);
  Writeln('not reached');
end.

(* Output:
waiting
Runtime error 210 at 00007FF68CBCFB02
*)
(* ExitCode: 210 *)
