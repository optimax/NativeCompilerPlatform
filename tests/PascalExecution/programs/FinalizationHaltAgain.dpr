program FinalizationHaltAgain;
{ Halt in a unit's finalization section (TO-DO-PAS "Native Pascal: Finalization Sections, ParamStr and Untyped
  Places"): the sections after it still run, each once, before the program ends with Halt's code, as Delphi's. }
uses
  FinalFirst, FinalSecond;

begin
  Note('main');
  NextCode := -6;
end.

(* Libraries: FinalFirst FinalSecond *)
(* Output:
1 FinalFirst initialized
2 FinalSecond initialized
3 main
4 FinalSecond finalized, ExitCode 0
5 FinalSecond from an anonymous method
6 FinalSecond halts with 6
7 FinalFirst finalized, ExitCode 6
8 TNoted's class destructor
*)
(* ExitCode: 6 *)
