program FinalizationRaise;
{ An exception the program does not handle (TO-DO-PAS "Native Pascal: Finalization Sections, ParamStr and Untyped
  Places"): its message written first, then the units' finalization sections run, SysUtils's among them, as Delphi
  runs them, with ExitCode the handler's code. }
uses
  SysUtils, FinalFirst, FinalSecond;

begin
  Note('main');
  raise Exception.Create('failed');
end.

(* Libraries: FinalFirst FinalSecond *)
(* Output:
1 FinalFirst initialized
2 FinalSecond initialized
3 main
4 FinalSecond finalized, ExitCode 1
5 FinalSecond from an anonymous method
6 FinalFirst finalized, ExitCode 1
7 TNoted's class destructor
*)
(* ExitCode: 1 *)
