unit FinalAcrossEnder;
{ A unit that ends two others by their finalization named as a procedure, FinalAcrossBase's twice (FinalizationAcross). }

interface

uses
  FinalAcrossBase, FinalAcrossQuiet;

procedure EndThem;

implementation

procedure EndThem;
begin
  WriteLn('FinalAcrossEnder: ending FinalAcrossBase and FinalAcrossQuiet');
  FinalAcrossBase.finalization;
  FinalAcrossQuiet.finalization;
  FinalAcrossBase.finalization;
  WriteLn('FinalAcrossEnder: ended them');
end;

initialization
finalization
  WriteLn('FinalAcrossEnder: finalization');
end.
