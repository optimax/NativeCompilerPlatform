program FinalizationHalt;
{ Halt runs the units' finalization sections (TO-DO-PAS "Native Pascal: Finalization Sections, ParamStr and Untyped
  Places") before the program ends, as Delphi's does, from a routine called in a try … finally, whose finally clause
  it does not run: ExitCode is Halt's code in them, and the program returns ExitCode as they leave it. }
uses
  FinalFirst, FinalSecond;

procedure Stop;
begin
  try
    Note('stopping');
    Halt(3);
  finally
    Note('not reached');
  end;
end;

begin
  Note('main');
  NextCode := 9;
  Stop;
  Note('not reached');
end.

(* Libraries: FinalFirst FinalSecond *)
(* Output:
1 FinalFirst initialized
2 FinalSecond initialized
3 main
4 stopping
5 FinalSecond finalized, ExitCode 3
6 FinalSecond from an anonymous method
7 FinalFirst finalized, ExitCode 9
8 TNoted's class destructor
*)
(* ExitCode: 9 *)
