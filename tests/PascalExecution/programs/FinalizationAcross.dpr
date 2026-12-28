program FinalizationAcross;
{ A unit's finalization named as a procedure by another unit (TO-DO-PAS "Native Pascal: A Unit's .nlib Calling Another Unit's
  Finalization"): FinalAcrossEnder ends FinalAcrossBase, whose finalization section runs once, and FinalAcrossQuiet, which
  has nothing to finalize, so that neither does anything at the program's end. Built from the units' sources, against
  their .nlib files, and by npas's command line with FinalAcrossEnder's .nlib written against its units' sources and the
  program built with their sources, and the other way, FinalAcrossEnder from its source and its units' .nlib files: the
  output the same, dcc64 37.0's with its units' .dcu files either way. }
{$APPTYPE CONSOLE}
uses
  FinalAcrossEnder, FinalAcrossBase, FinalAcrossQuiet;

begin
  WriteLn('program: started');
  EndThem;
  FinalAcrossQuiet.finalization;
  WriteLn('program: ended');
end.

(* Libraries: FinalAcrossBase FinalAcrossQuiet FinalAcrossEnder *)
(* Output:
FinalAcrossBase: initialization
program: started
FinalAcrossEnder: ending FinalAcrossBase and FinalAcrossQuiet
FinalAcrossBase: finalization
FinalAcrossEnder: ended them
program: ended
FinalAcrossEnder: finalization
*)
