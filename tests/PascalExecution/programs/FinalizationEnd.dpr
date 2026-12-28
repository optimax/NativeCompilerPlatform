program FinalizationEnd;
{ The units' finalization sections (TO-DO-PAS "Native Pascal: Finalization Sections, ParamStr and Untyped Places"), run
  after the main block in the reverse order of their initialization, as Delphi runs them: FinalSecond's, which uses
  FinalFirst, then FinalFirst's, then the class destructor of FinalFirst's class. Exit ends the main block; the
  program returns ExitCode as the finalization sections leave it, FinalSecond's setting it to 4. }
uses
  FinalFirst, FinalSecond;

begin
  Note('main');
  ExitCode := 2;
  NextCode := 4;
  if NextCode <> 0 then
    Exit;
  Note('not reached');
end.

(* Libraries: FinalFirst FinalSecond *)
(* Output:
1 FinalFirst initialized
2 FinalSecond initialized
3 main
4 FinalSecond finalized, ExitCode 2
5 FinalSecond from an anonymous method
6 FinalFirst finalized, ExitCode 4
7 TNoted's class destructor
*)
(* ExitCode: 4 *)
